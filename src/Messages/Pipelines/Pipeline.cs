using System.Collections.Concurrent;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines.Filters;
using ABox.Messages.Pipelines.Stages;
using ABox.Types.Generics;
using ABox.Types.Scan;
using ABox.Types.Scan.Implementations;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Messages.Pipelines;

public sealed class Pipeline
{
    private readonly IServiceProvider services;
    private readonly Lazy<IRunner> runner;
    private readonly TypesOf? types;
    private readonly ConcurrentDictionary<Type, MessageStages> stages = new();
    private readonly ConcurrentDictionary<HandlerMatch, IHandleCall> calls = new();
    private readonly ConcurrentDictionary<Type, HandlerChoice> choices = new();
    private readonly ConcurrentDictionary<Type, ScopedStages> scoped = new();
    private HandlerSource? own;

    internal Pipeline(PipelineDefinition definition, IServiceProvider services)
    {
        Definition = definition;
        this.services = services;
        types = services.GetService<TypesOf>();
        runner = new Lazy<IRunner>(() => CreateRunner(definition, services));
    }

    internal PipelineDefinition Definition { get; }

    internal Type Message => Definition.Message;

    public Task<Envelope<TResult>> SendAsync<TResult>(object message, CancellationToken ct = default)
    {
        return RunOwnAsync<TResult>(message, envelope => EnvelopeResults.Of<TResult>(envelope), ct);
    }

    public Task<Envelope<Unit>> SendAsync(IMessage message, CancellationToken ct = default)
    {
        return RunOwnAsync(message, EnvelopeResults.OfReactions, ct);
    }

    private async Task<Envelope<T>> RunOwnAsync<T>(object message, Func<Envelope, Envelope<T>> outcomeOf, CancellationToken ct)
    {
        if(message is null)
        {
            throw new ArgumentNullException(nameof(message));
        }
        CheckReaches(message);
        Type type = message.GetType();
        HandlerChoice choice = choices.GetOrAdd(type, ChoiceOf);
        if(choice.Tie is { } tie)
        {
            throw new InvalidOperationException(tie);
        }
        Envelope envelope = StagesOf(type).Create(message, CurrentEnvelope.Value, services, ct);
        return (await OutcomeAsync(choice, envelope, outcomeOf)).From(envelope);
    }

    private async Task<Envelope<T>> OutcomeAsync<T>(HandlerChoice choice, Envelope envelope, Func<Envelope, Envelope<T>> outcomeOf)
    {
        if(choice.NoHandler is { } text)
        {
            return new Error(PipelineRun.NoHandlerCode, text);
        }
        try
        {
            await RunAsync(envelope, choice.Handlers, choice.Responder, true);
            return outcomeOf(envelope);
        }
        catch(Exception e)
            when(e is not OperationCanceledException || !envelope.Cancellation.IsCancellationRequested)
        {
            return e;
        }
    }

    private HandlerChoice ChoiceOf(Type message)
    {
        return HandlerChoice.Of(message, own ??= OwnHandlers());
    }

    internal static Pipeline Standalone(PipelineDefinition definition, IServiceProvider services)
    {
        definition.Handlers.Where(h => h.IsGenericTypeDefinition).ToList().ForEach(MessageTypes.CheckOpenHandler);
        ThrowStop busDefault = services.GetService<PipelineDefaults>()?.ThrowStop ?? ThrowStop.Handler;
        return new(definition with { ThrowStop = definition.ThrowStop ?? busDefault }, services);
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
        Envelope envelope, IReadOnlyList<HandlerMatch> handlers, HandlerMatch? responder, bool alone)
    {
        envelope.Restart();
        if(Definition.FromOriginal)
        {
            envelope.RestoreOriginal();
        }
        PipelineRun run = new PipelineRun(this, handlers, responder, alone);
        await runner.Value.RunAsync(envelope, run.ExecuteAsync);
    }

    internal MessageStages StagesOf(Type message)
    {
        return stages.GetOrAdd(message, MakeStages);
    }

    internal ScopedStages ScopedOf(Envelope envelope)
    {
        Type message = envelope.Message.GetType();
        if(scoped.TryGetValue(message, out ScopedStages? found))
        {
            return found;
        }
        ScopedStages made = ScopedStages.Of(StagesOf(message), Definition, envelope);
        return made.Complete ? scoped.GetOrAdd(message, made) : made;
    }

    internal async Task<IMessageResult> CallAsync(HandlerMatch handler, object instance, Envelope envelope)
    {
        IHandleCall call = calls.GetOrAdd(handler, HandleCalls.For);
        return await call.CallAsync(instance, envelope);
    }

    private static IRunner CreateRunner(PipelineDefinition definition, IServiceProvider services)
    {
        try
        {
            return (IRunner)ActivatorUtilities.GetServiceOrCreateInstance(services, definition.Runner);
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

    private MessageStages MakeStages(Type message)
    {
        List<ServiceImplementation> hooks = Definition.HookBases.SelectMany(b => FoundFor(b, message)).ToList();
        IEnumerable<ServiceImplementation> validators = Definition.ValidatorBases.SelectMany(b => FoundFor(b, message))
            .Where(v => Definition.Accepts(typeof(IValidator), v.Implementation) != Acceptance.Refuse);
        return new MessageStages(message)
        {
            Validators = NearestFirst(validators, message),
            BeforeHooks = NearestFirst(Accepted(hooks, typeof(IBeforeHook)), message),
            AfterHooks = NearestFirst(Accepted(hooks, typeof(IAfterHook)), message),
        };
    }
}
