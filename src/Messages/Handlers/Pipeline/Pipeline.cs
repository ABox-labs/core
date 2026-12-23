using System.Collections.Concurrent;
using ABox.Messages.Contracts;
using ABox.TypeScan;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Messages.Handlers;

public sealed class Pipeline
{
    private readonly IServiceProvider services;
    private readonly IRunner runner;
    private readonly TypesOf? types;
    private readonly ConcurrentDictionary<Type, MessageRoute> routes = new();
    private readonly ConcurrentDictionary<HandlerKey, IHandleCall> calls = new();
    private readonly ConcurrentDictionary<Type, OwnPlan> ownPlans = new();
    private readonly ConcurrentDictionary<Type, ScopedRoute> scoped = new();
    private HandlerSource? own;

    internal Pipeline(PipelineDefinition definition, IServiceProvider services)
    {
        Definition = definition;
        this.services = services;
        types = services.GetService<TypesOf>();
        runner = CreateRunner(definition, services);
    }

    internal PipelineDefinition Definition { get; }

    internal Type Message => Definition.Message;

    public async Task<Result<TResult>> SendAsync<TResult>(object message, CancellationToken ct = default)
    {
        return EnvelopeResults.Of<TResult>(await RunOwnAsync(message, ct));
    }

    public async Task<Result> SendAsync(IMessage message, CancellationToken ct = default)
    {
        return EnvelopeResults.OfReactions(await RunOwnAsync(message, ct));
    }

    private async Task<Envelope> RunOwnAsync(object message, CancellationToken ct)
    {
        if(message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }
        CheckReaches(message);
        Type type = message.GetType();
        OwnPlan plan = ownPlans.GetOrAdd(type, OwnPlanOf);
        if(plan.Tie is { } tie)
        {
            throw new InvalidOperationException(tie);
        }
        if(plan.NoHandler is { } text)
        {
            Envelope missing = routes.GetOrAdd(type, Route).Create(message, CurrentEnvelope.Value, services, ct);
            missing.Accept(EnvelopeResults.Failed(type, new Error(PipelineRun.NoHandlerCode, text)));
            return missing;
        }
        return await RunAsync(message, services, ct, plan.Handlers, plan.Responder);
    }

    private OwnPlan OwnPlanOf(Type type)
    {
        HandlerSource source = own ??= OwnHandlers();
        IReadOnlyList<RouteHandler> handlers = PublishPlan.Chosen(type, source.For(type), out string? tie);
        RouteHandler? responder = PublishPlan.ResponderOf(type, handlers);
        bool missing = tie is null && (handlers.Count == 0 || (MessageTypes.ResponseOf(type) is not null && responder is null));
        return new(handlers, responder, tie,
            missing ? PublishPlan.NoHandlerText(type, handlers, source.CloseFailures(type)) : null);
    }

    internal static Pipeline Standalone(PipelineDefinition definition, IServiceProvider services)
    {
        definition.Handlers.Where(h => h.IsGenericTypeDefinition).ToList().ForEach(MessageTypes.CheckOpenHandler);
        ThrowStop busDefault = services.GetService<BusSettings>()?.ThrowStop ?? ThrowStop.Handler;
        return new(definition with { ThrowStop = definition.ThrowStop ?? busDefault }, services);
    }

    internal async Task<Envelope> RunAsync(
        object message, IServiceProvider scope, CancellationToken ct, IReadOnlyList<RouteHandler> handlers,
        RouteHandler? responder)
    {
        CheckReaches(message);
        Envelope envelope = routes.GetOrAdd(message.GetType(), Route).Create(message, CurrentEnvelope.Value, scope, ct);
        await RunAsync(envelope, handlers, responder, true);
        return envelope;
    }

    private void CheckReaches(object message)
    {
        if(!MessageTypes.Reaches(message.GetType(), Definition.Message))
        {
            throw new ArgumentException(
                $"{message.GetType().FullName} is not a {Definition.Message.Name}, "
                + "so this pipeline cannot run it.",
                nameof(message));
        }
    }

    internal async Task RunAsync(
        Envelope envelope, IReadOnlyList<RouteHandler> handlers, RouteHandler? responder, bool alone)
    {
        envelope.Restart();
        if(Definition.FromOriginal)
        {
            envelope.RestoreOriginal();
        }
        PipelineRun run = new PipelineRun(this, handlers, responder, alone);
        await runner.RunAsync(envelope, run.ExecuteAsync);
    }

    internal MessageRoute RouteOf(Type message)
    {
        return routes.GetOrAdd(message, Route);
    }

    internal ScopedRoute ScopedOf(Envelope envelope)
    {
        Type message = envelope.Message.GetType();
        if(scoped.TryGetValue(message, out ScopedRoute? found))
        {
            return found;
        }
        ScopedRoute made = ScopedRoute.Of(RouteOf(message), Definition, envelope);
        return made.Complete ? scoped.GetOrAdd(message, made) : made;
    }

    internal async Task<IMessageResult> CallAsync(RouteHandler handler, object instance, Envelope envelope)
    {
        IHandleCall call = calls.GetOrAdd(new HandlerKey(handler.Handler, handler.Message), _ => HandleCalls.For(handler));
        return await call.CallAsync(instance, envelope);
    }

    private static IRunner CreateRunner(PipelineDefinition definition, IServiceProvider services)
    {
        try
        {
            return (IRunner)ActivatorUtilities.CreateInstance(services, definition.Runner);
        }
        catch(InvalidOperationException e)
        {
            throw new InvalidOperationException(
                $"The pipeline of {definition.Message.Name} cannot create its runner {definition.Runner.FullName}: "
                + $"{e.Message} Register each service of the runner constructor, "
                + "or give the runner a public constructor.", e);
        }
    }

    private HandlerSource OwnHandlers()
    {
        return new(Scanned().Where(Definition.Takes).Concat(Definition.Handlers).Distinct());
    }

    private IEnumerable<Type> Scanned()
    {
        return Definition.HandlerBases.Count > 0 ? Definition.HandlerBases.SelectMany(HandlersDerivedFrom)
            : types is null || Definition.Handlers.Count > 0 ? []
            : MessageTypes.HandlersIn(types);
    }

    private IEnumerable<Type> HandlersDerivedFrom(Type handlerBase)
    {
        return types is null
            ? throw new InvalidOperationException(
                $"Where<IHandler>({handlerBase.Name}) needs the module types, and these services have none. "
                + "Build the pipeline from services that have a type scan (AddTypeScan), "
                + "or list the handlers with Handlers(typeof(...)).")
            : MessageTypes.HandlersIn(types).Where(h => MessageTypes.DerivesFrom(h, handlerBase));
    }

    private static Type[] NearestFirst(IEnumerable<ServiceImplementation> found, Type message)
    {
        return [.. MessageTypes.NearestPerDefinition(
                MessageTypes.NearestFirst(
                    found.Where(t => MessageTypes.Applies(MessageOf(t), message)), MessageOf),
                t => t.Implementation,
                MessageOf)
            .Select(t => t.Implementation)
            .Distinct()];
    }

    private static Type MessageOf(ServiceImplementation found)
    {
        return found.Service.GetGenericArguments()[0];
    }

    private IEnumerable<ServiceImplementation> FoundFor(Type genericBase, Type message)
    {
        IReadOnlyList<ServiceImplementation> found = types?.Of(genericBase) ?? [];
        return found.Where(f => !f.Implementation.IsGenericTypeDefinition)
            .Concat(found.Where(f => f.Implementation.IsGenericTypeDefinition)
                .SelectMany(open => ClosedFor(open, genericBase, message)));
    }

    private static IEnumerable<ServiceImplementation> ClosedFor(ServiceImplementation open, Type genericBase, Type message)
    {
        return OpenGenerics.ForArgument(open.Implementation, open.Service.GetGenericArguments()[0], message)
            .Select(closed => (ClosedBase.Of(closed, genericBase) ?? ClosedBase.InterfaceOf(closed, genericBase)) is { } service
                ? new ServiceImplementation(service, closed)
                : null)
            .OfType<ServiceImplementation>();
    }

    private IEnumerable<ServiceImplementation> Accepted(IEnumerable<ServiceImplementation> hooks, Type kind)
    {
        return hooks.Where(h => kind.IsAssignableFrom(h.Implementation) && Definition.Accepts(kind, h.Implementation) != Acceptance.Refuse);
    }

    private MessageRoute Route(Type message)
    {
        List<ServiceImplementation> hooks = Definition.HookBases.SelectMany(b => FoundFor(b, message)).ToList();
        IEnumerable<ServiceImplementation> validators = Definition.ValidatorBases.SelectMany(b => FoundFor(b, message))
            .Where(v => Definition.Accepts(typeof(IValidation), v.Implementation) != Acceptance.Refuse);
        return new MessageRoute(message)
        {
            Validators = NearestFirst(validators, message),
            BeforeHooks = NearestFirst(Accepted(hooks, typeof(IBeforeCall)), message),
            AfterHooks = NearestFirst(Accepted(hooks, typeof(IAfterCall)), message),
        };
    }
}
