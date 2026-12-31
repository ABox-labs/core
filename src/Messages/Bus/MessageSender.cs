using System.Collections.Concurrent;
using System.Reflection;
using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Bus.Routes;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines.Stages;

namespace ABox.Messages.Bus;

internal sealed class MessageSender(Router router)
{
    private static readonly MethodInfo typed = typeof(MessageSender).GetMethod(nameof(SendTypedAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    private readonly ConcurrentDictionary<Type, Func<object, Envelope?, IServiceProvider, CancellationToken, Envelope>> creators = new();
    private readonly ConcurrentDictionary<Type, Func<object, MessageBus, CancellationToken, Task<Envelope<object?>>>> untypedSends = new();
    private readonly ConcurrentDictionary<Type, StageLists> eachMessage = new();

    internal Task<Envelope<TResponse>> SendAsync<TResponse>(IMessage<TResponse> message, MessageBus bus, CancellationToken ct)
    {
        return RunAsync(message, bus, EnvelopeResults.OfSend<TResponse>, ct);
    }

    internal async Task<Envelope<Unit>> SendAsync(IMessage message, MessageBus bus, CancellationToken ct)
    {
        return MessageResponses.HasResponse(message.GetType())
            ? (await SendObjectAsync(message, bus, ct)).To(_ => Unit.Value)
            : await RunAsync(message, bus, EnvelopeResults.OfSend, ct);
    }

    internal Task<Envelope<object?>> SendObjectAsync(object message, MessageBus bus, CancellationToken ct)
    {
        return untypedSends.GetOrAdd(message.GetType(), UntypedSendOf)(message, bus, ct);
    }

    private Func<object, MessageBus, CancellationToken, Task<Envelope<object?>>> UntypedSendOf(Type message)
    {
        Type? response = MessageResponses.ResponseOf(message);
        if(response is null)
        {
            return message is { IsClass: true } && typeof(IMessage).IsAssignableFrom(message)
                ? SendPlainAsync
                : throw new InvalidOperationException(
                    $"{message.FullName} is not a message, so the bus cannot send it. A message implements IMessage.");
        }
        return (Func<object, MessageBus, CancellationToken, Task<Envelope<object?>>>)typed.MakeGenericMethod(response)
            .CreateDelegate(typeof(Func<object, MessageBus, CancellationToken, Task<Envelope<object?>>>), this);
    }

    private async Task<Envelope<object?>> SendTypedAsync<TResponse>(object message, MessageBus bus, CancellationToken ct)
    {
        return (await SendAsync((IMessage<TResponse>)message, bus, ct)).To<object?>(value => value);
    }

    private async Task<Envelope<object?>> SendPlainAsync(object message, MessageBus bus, CancellationToken ct)
    {
        return (await SendAsync((IMessage)message, bus, ct)).To<object?>(_ => null);
    }

    private async Task<Envelope<T>> RunAsync<T>(
        object message, MessageBus bus, Func<Envelope, Envelope<T>> outcomeOf, CancellationToken ct)
    {
        Type type = message.GetType();
        Route route = router.RouteOf(type);
        if(route.Tie is { } tie)
        {
            throw new InvalidOperationException(tie);
        }
        Envelope envelope = creators.GetOrAdd(type, t => new MessageStages(t).Create)(message, CurrentEnvelope.Value, bus.Services, ct);
        return (await OutcomeAsync(route, envelope, outcomeOf)).From(envelope);
    }

    private async Task<Envelope<T>> OutcomeAsync<T>(Route route, Envelope envelope, Func<Envelope, Envelope<T>> outcomeOf)
    {
        if(route.NoHandler is { } text)
        {
            return new Error(PipelineRun.NoHandlerCode, text);
        }
        CurrentEnvelope.Value = envelope;
        FirstFault fault = new FirstFault(envelope);
        IReadOnlyList<IAfterHook> afterHooks = [];
        try
        {
            StageBehaviours each = StageBehaviours.Of(EachMessageOf(route, envelope), envelope, made => afterHooks = made);
            envelope.Stage = EnvelopeStage.Validate;
            if(PipelineRun.Passes(each.Validators, envelope))
            {
                envelope.Stage = EnvelopeStage.BeforeHooks;
                if(await PipelineRun.BeforeAsync(each.BeforeHooks, envelope))
                {
                    await RunStepsAsync(route, envelope);
                }
            }
        }
        catch(Exception e)
        {
            fault.Add(e);
        }
        envelope.EndSteps();
        envelope.KeepError();
        if(afterHooks.Count > 0)
        {
            EnvelopeResults.Settle(envelope);
            envelope.Stage = EnvelopeStage.AfterHooks;
            await PipelineRun.EachAfterAsync(afterHooks, envelope, fault);
        }
        fault.ThrowIfCanceled();
        return fault.Exception is { } exception ? exception : outcomeOf(envelope);
    }

    private async Task RunStepsAsync(Route route, Envelope envelope)
    {
        foreach(RouteStep step in route.Steps)
        {
            await step.Pipeline.RunAsync(envelope, step.Handlers, step.Responder, false);
            if(step.Responder is not null)
            {
                envelope.KeepResponse(EnvelopeResults.OutcomeOf(envelope));
            }
            envelope.KeepError();
            if(envelope.State is EnvelopeState.Rejected or EnvelopeState.Faulted)
            {
                return;
            }
        }
    }

    private StageLists EachMessageOf(Route route, Envelope envelope)
    {
        Type type = envelope.Message.GetType();
        if(eachMessage.TryGetValue(type, out StageLists? found))
        {
            return found;
        }
        List<ScopedStages> stages = [.. route.Steps.Select(step => step.Pipeline.ScopedOf(envelope))];
        StageLists made = stages.Aggregate(StageLists.None, (lists, stage) => lists.And(stage.At(TriggerScope.EachMessage)));
        return stages.TrueForAll(stage => stage.Complete) ? eachMessage.GetOrAdd(type, made) : made;
    }
}
