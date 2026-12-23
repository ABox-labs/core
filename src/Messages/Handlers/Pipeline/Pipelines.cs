using System.Collections.Concurrent;
using System.Reflection;
using ABox.Messages.Contracts;
using ABox.TypeScan;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ABox.Messages.Handlers;

public sealed class Pipelines
{
    private static readonly MethodInfo untyped = typeof(Pipelines).GetMethod(nameof(UntypedAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    private readonly IServiceProvider root;
    private readonly IReadOnlyList<Pipeline> pipelines;
    private readonly Pipeline fallback;
    private readonly ConcurrentDictionary<Type, PublishPlan> plans = new();
    private readonly ConcurrentDictionary<Type, Func<object, Envelope?, IServiceProvider, CancellationToken, Envelope>> creators = new();
    private readonly ConcurrentDictionary<HandlerKey, IReadOnlyList<Pipeline>> owners = new();
    private readonly ConcurrentDictionary<Type, Func<object, Bus, CancellationToken, Task<IMessageResult>>> untypedRuns = new();
    private readonly HandlerSource appTypes;
    private readonly BusSettings settings;
    private readonly ConcurrentDictionary<Type, ScopeLists> eachPublish = new();
    private readonly Lazy<IReadOnlyList<Type>> handled;
    private readonly ConcurrentDictionary<Type, bool> handles = new();

    internal Pipelines(
        IServiceProvider root, IEnumerable<PipelineDefinition> definitions, BusSettings settings)
    {
        this.root = root;
        this.settings = settings;
        List<PipelineDefinition> all = [.. definitions.Select(WithBusDefaults)];
        pipelines = [.. all.Select(d => new Pipeline(d, root))];
        fallback = new Pipeline(WithBusDefaults(settings.Fallback()), root);
        TypesOf? types = root.GetService<TypesOf>();
        List<Type> listed = [.. all.SelectMany(d => d.Handlers)];
        listed.Where(h => h.IsGenericTypeDefinition).ToList().ForEach(MessageTypes.CheckOpenHandler);
        appTypes = new HandlerSource([.. (types is null ? [] : MessageTypes.HandlersIn(types)).Concat(listed).Distinct()]);
        handled = new(() => [.. (types is null ? [] : MessageTypes.HandlersIn(types))
            .SelectMany(MessageTypes.OfHandler)
            .SelectMany(OpenFormsOf)
            .Distinct()]);
        Router = new ScopeRouter(
            root.GetService<ILoggerFactory>()?.CreateLogger("Messages.ScopeRouter") ?? NullLogger.Instance);
    }

    internal ScopeRouter Router { get; }

    private PipelineDefinition WithBusDefaults(PipelineDefinition definition)
    {
        return definition with { ThrowStop = definition.ThrowStop ?? settings.ThrowStop };
    }

    internal async Task<Result<TResponse>> PublishAsync<TResponse>(IMessage<TResponse> message, Bus bus, CancellationToken ct)
    {
        if(message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }
        return PublishResults.Typed<TResponse>(await RunPublishAsync(message, bus, ct));
    }

    internal Task<Result> PublishAsync(IMessage message, Bus bus, CancellationToken ct)
    {
        if(message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }
        if(EnvelopeResults.HasResponse(message.GetType()))
        {
            return WithNoValueAsync(PublishObjectAsync(message, bus, ct));
        }
        return WithoutResponseAsync(message, bus, ct);
    }

    private async Task<Result> WithoutResponseAsync(IMessage message, Bus bus, CancellationToken ct)
    {
        return PublishResults.Untyped(await RunPublishAsync(message, bus, ct));
    }

    private static async Task<Result> WithNoValueAsync(Task<IMessageResult> typed)
    {
        IMessageResult result = await typed;
        Result plain = result.Error is { } error ? (Result)error : Result.Success;
        return result is IEnvelopeResult { Envelope: { } envelope } ? plain.On(envelope) : plain;
    }

    internal Task<IMessageResult> PublishObjectAsync(object message, Bus bus, CancellationToken ct)
    {
        if(message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }
        return untypedRuns.GetOrAdd(message.GetType(), UntypedRun)(message, bus, ct);
    }

    public bool Handles(Type message)
    {
        return handles.GetOrAdd(message, type => handled.Value.Any(handledType => MessageTypes.Reaches(type, handledType)));
    }

    public void CheckStart()
    {
        if(root.GetService<TypesOf>() is not { } types)
        {
            return;
        }
        MessageChecks checks = root.GetService<MessageChecks>() ?? new MessageChecks();
        ILogger? log = root.GetService<ILoggerFactory>()?.CreateLogger("Messages");
        ThrowIfAny([.. MessageTypes.UnclosedErrors(types)]);
        List<Type> known = MessageTypes.MessagesIn(types).ToList();
        ThrowIfAny(ShapeErrors(types, known));
        List<string> reported = new List<string>();
        ThrowIfAny(PlanErrors(known, checks, (level, text) =>
        {
            switch(level)
            {
                case MessageCheckLevel.Error:
                    reported.Add(text);
                    break;
                case MessageCheckLevel.Warning:
                    log?.LogWarning("{Check}", text);
                    break;
                case MessageCheckLevel.Info:
                    log?.LogInformation("{Check}", text);
                    break;
            }
        }));
        ThrowIfAny(reported);
    }

    private static void ThrowIfAny(List<string> errors)
    {
        if(errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }
    }

    private static IEnumerable<Type> OpenFormsOf(Type message)
    {
        return message.IsGenericParameter ? message.GetGenericParameterConstraints()
            : message.ContainsGenericParameters ? [message.GetGenericTypeDefinition()]
            : [message];
    }

    private List<string> ShapeErrors(TypesOf types, List<Type> known)
    {
        List<string> errors = new List<string>();
        foreach(Type? handler in appTypes.Closed.Where(types.Scope.InNamespaces))
        {
            foreach(Type message in MessageTypes.OfHandler(handler))
            {
                try
                {
                    Pipeline owner = OwnersOf(new RouteHandler(message, handler))[0];
                    if(settings.WithoutDefaultPipeline && owner == fallback)
                    {
                        errors.Add(OrphanBehaviours.HandlerText(handler, message));
                    }
                }
                catch(InvalidOperationException tie)
                {
                    errors.Add(tie.Message);
                }
            }
        }
        if(settings.WithoutDefaultPipeline)
        {
            errors.AddRange(new OrphanBehaviours(types, pipelines, known).Hooks());
        }
        foreach(Type message in known)
        {
            try
            {
                MessageTypes.ResponseOf(message);
            }
            catch(InvalidOperationException twoResponses)
            {
                errors.Add(twoResponses.Message);
            }
        }
        return errors;
    }

    private List<string> PlanErrors(List<Type> known, MessageChecks checks, Action<MessageCheckLevel, string> report)
    {
        List<string> errors = new List<string>();
        foreach(Type message in known)
        {
            PublishPlan plan = PlanOf(message);
            if(plan.Tie is { } tie)
            {
                errors.Add(tie);
                continue;
            }
            if(plan.NoHandler is { } text)
            {
                report(checks.NoHandler, $"{text} Each publish of it gives the error {PipelineRun.NoHandlerCode}.");
                continue;
            }
            if(plan.Runs.All(r => r.Pipeline == fallback))
            {
                report(checks.OnlyDefault,
                    $"{message.FullName} has handlers only in the default pipeline: "
                    + string.Join(", ", plan.Runs.SelectMany(r => r.Handlers).Select(h => h.Handler.Name).Distinct())
                    + ". Its kind has no pipeline of its own.");
            }
        }
        return errors;
    }

    private async Task<IMessageResult> UntypedAsync<TResponse>(object message, Bus bus, CancellationToken ct)
    {
        return await PublishAsync((IMessage<TResponse>)message, bus, ct);
    }

    private async Task<IMessageResult> UntypedReactionsAsync(object message, Bus bus, CancellationToken ct)
    {
        return await PublishAsync((IMessage)message, bus, ct);
    }

    private Func<object, Bus, CancellationToken, Task<IMessageResult>> UntypedRun(Type message)
    {
        Type? response = MessageTypes.ResponseOf(message);
        if(response is null)
        {
            return message is { IsClass: true } && typeof(IMessage).IsAssignableFrom(message)
                ? UntypedReactionsAsync
                : throw new InvalidOperationException(
                    $"{message.FullName} is not a message, so the bus cannot publish it. A message implements IMessage.");
        }
        return (Func<object, Bus, CancellationToken, Task<IMessageResult>>)untyped.MakeGenericMethod(response)
            .CreateDelegate(typeof(Func<object, Bus, CancellationToken, Task<IMessageResult>>), this);
    }

    private async Task<PublishRun> RunPublishAsync(object message, Bus bus, CancellationToken ct)
    {
        Type type = message.GetType();
        PublishPlan plan = PlanOf(type);
        if(plan.Tie is { } tie)
        {
            throw new InvalidOperationException(tie);
        }
        Envelope envelope = creators.GetOrAdd(type, t => new MessageRoute(t).Create)(message, CurrentEnvelope.Value, bus.Services, ct);
        PublishRun run = new PublishRun(envelope);
        if(plan.NoHandler is { } text)
        {
            envelope.Accept(EnvelopeResults.Failed(type, new Error(PipelineRun.NoHandlerCode, text)));
            run.Fail(envelope.Error!);
            return run;
        }
        CurrentEnvelope.Value = envelope;
        FirstFault fault = new FirstFault(envelope);
        IReadOnlyList<IAfterCall> afterHooks = [];
        try
        {
            RunBehaviours each = RunBehaviours.Of(EachPublishOf(plan.Runs, envelope), envelope, made => afterHooks = made);
            envelope.Stage = EnvelopeStage.Validate;
            if(PipelineRun.Passes(each.Validators, envelope))
            {
                envelope.Stage = EnvelopeStage.BeforeHooks;
                if(await PipelineRun.BeforeAsync(each.BeforeHooks, envelope))
                {
                    await RunEachAsync(plan.Runs, run, bus);
                }
            }
        }
        catch(Exception e)
        {
            fault.Add(e);
        }
        envelope.EndLocalRuns();
        if(envelope.Error is { } stopped)
        {
            run.Fail(stopped);
        }
        if(afterHooks.Count > 0)
        {
            PublishResults.Settle(run);
            envelope.Stage = EnvelopeStage.AfterHooks;
            await PipelineRun.EachAfterAsync(afterHooks, envelope, fault);
        }
        fault.ThrowIfAny();
        return run;
    }

    private async Task RunEachAsync(IReadOnlyList<LocalRun> runs, PublishRun run, Bus bus)
    {
        Envelope envelope = run.Envelope;
        foreach(LocalRun local in runs)
        {
            await local.Pipeline.RunAsync(envelope, local.Handlers, local.Responder, false);
            if(local.Pipeline.Definition.AcrossScopes)
            {
                object message = local.Pipeline.Definition.FromOriginal ? envelope.OriginalMessage : envelope.Message;
                Router.Route(new ScopeRun(local.Pipeline, message, local.Handlers, local.Responder), bus);
            }
            if(local.Responder is not null)
            {
                run.Responded(EnvelopeResults.OutcomeOf(envelope), envelope.OutcomeOfResponder);
            }
            if(envelope.Error is { } error)
            {
                run.Fail(error);
            }
            if(envelope.State is EnvelopeState.Rejected or EnvelopeState.Faulted)
            {
                return;
            }
        }
    }

    private ScopeLists EachPublishOf(IReadOnlyList<LocalRun> runs, Envelope envelope)
    {
        Type type = envelope.Message.GetType();
        if(eachPublish.TryGetValue(type, out ScopeLists? found))
        {
            return found;
        }
        List<ScopedRoute> routes = [.. runs.Select(local => local.Pipeline.ScopedOf(envelope))];
        ScopeLists made = routes.Aggregate(ScopeLists.None, (each, route) => each.And(route.At(TriggerScope.EachPublish)));
        return routes.TrueForAll(route => route.Complete) ? eachPublish.GetOrAdd(type, made) : made;
    }

    private PublishPlan PlanOf(Type message)
    {
        return plans.GetOrAdd(message, m => PublishPlan.Of(
            m, appTypes.For(m), appTypes.CloseFailures(m), h => OwnersOf(h)[0], pipelines, fallback));
    }

    private IReadOnlyList<Pipeline> OwnersOf(RouteHandler handler)
    {
        return owners.GetOrAdd(
            new HandlerKey(handler.Handler, handler.Message),
            key => [HandlerPlacement.OwnerOf(key.Handler, key.Message, pipelines, fallback)]);
    }
}
