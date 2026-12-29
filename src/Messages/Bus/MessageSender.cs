using System.Collections.Concurrent;
using System.Reflection;
using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Bus.Routes;
using ABox.Messages.Bus.Scopes;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines.Stages;

namespace ABox.Messages.Bus;

internal sealed class MessageSender(Router router, ScopeRouter scopes)
{
    private static readonly MethodInfo typed = typeof(MessageSender).GetMethod(nameof(SendTypedAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    private readonly ConcurrentDictionary<Type, Func<object, Envelope?, IServiceProvider, CancellationToken, Envelope>> creators = new();
    private readonly ConcurrentDictionary<Type, Func<object, MessageBus, CancellationToken, Task<IMessageResult>>> untypedSends = new();
    private readonly ConcurrentDictionary<Type, StageLists> eachMessage = new();

    internal async Task<Result<TResponse>> SendAsync<TResponse>(IMessage<TResponse> message, MessageBus bus, CancellationToken ct)
    {
        return EnvelopeResults.OfSend<TResponse>(await RunAsync(message, bus, ct));
    }

    internal async Task<Result> SendAsync(IMessage message, MessageBus bus, CancellationToken ct)
    {
        return MessageResponses.HasResponse(message.GetType())
            ? WithNoValue(await SendObjectAsync(message, bus, ct))
            : EnvelopeResults.OfSend(await RunAsync(message, bus, ct));
    }

    internal Task<IMessageResult> SendObjectAsync(object message, MessageBus bus, CancellationToken ct)
    {
        return untypedSends.GetOrAdd(message.GetType(), UntypedSendOf)(message, bus, ct);
    }

    private static Result WithNoValue(IMessageResult result)
    {
        Result plain = result.Error is { } error ? (Result)error : Result.Success;
        return result.Envelope is { } envelope ? plain.On(envelope) : plain;
    }

    private Func<object, MessageBus, CancellationToken, Task<IMessageResult>> UntypedSendOf(Type message)
    {
        Type? response = MessageResponses.ResponseOf(message);
        if(response is null)
        {
            return message is { IsClass: true } && typeof(IMessage).IsAssignableFrom(message)
                ? SendPlainAsync
                : throw new InvalidOperationException(
                    $"{message.FullName} is not a message, so the bus cannot send it. A message implements IMessage.");
        }
        return (Func<object, MessageBus, CancellationToken, Task<IMessageResult>>)typed.MakeGenericMethod(response)
            .CreateDelegate(typeof(Func<object, MessageBus, CancellationToken, Task<IMessageResult>>), this);
    }

    private async Task<IMessageResult> SendTypedAsync<TResponse>(object message, MessageBus bus, CancellationToken ct)
    {
        return await SendAsync((IMessage<TResponse>)message, bus, ct);
    }

    private async Task<IMessageResult> SendPlainAsync(object message, MessageBus bus, CancellationToken ct)
    {
        return await SendAsync((IMessage)message, bus, ct);
    }

    private async Task<Envelope> RunAsync(object message, MessageBus bus, CancellationToken ct)
    {
        Type type = message.GetType();
        Route route = router.RouteOf(type);
        if(route.Tie is { } tie)
        {
            throw new InvalidOperationException(tie);
        }
        Envelope envelope = creators.GetOrAdd(type, t => new MessageStages(t).Create)(message, CurrentEnvelope.Value, bus.Services, ct);
        if(route.NoHandler is { } text)
        {
            envelope.Accept(EnvelopeResults.Failed(type, new Error(PipelineRun.NoHandlerCode, text)));
            envelope.KeepError();
            return envelope;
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
                    await RunStepsAsync(route, envelope, bus);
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
        fault.ThrowIfAny();
        return envelope;
    }

    internal async Task<Envelope> RunFromAsync(ScopeRun run, MessageBus bus)
    {
        RouteStep step = router.RouteOf(run.Sent).Steps[run.Step];
        return await step.Pipeline.RunAsync(run.Message, bus.Services, CancellationToken.None, step.Handlers, step.Responder);
    }

    private async Task RunStepsAsync(Route route, Envelope envelope, MessageBus bus)
    {
        for(int i = 0; i < route.Steps.Count; i++)
        {
            RouteStep step = route.Steps[i];
            await step.Pipeline.RunAsync(envelope, step.Handlers, step.Responder, false);
            if(step.Pipeline.Definition.AcrossScopes)
            {
                object message = step.Pipeline.Definition.FromOriginal ? envelope.OriginalMessage : envelope.Message;
                scopes.Route(new ScopeRun(envelope.OriginalMessage.GetType(), i, message), bus);
            }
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
