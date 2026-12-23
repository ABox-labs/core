using ABox.Messages.Contracts;
using ABox.TypeScan;

namespace ABox.Messages.Handlers;

internal sealed class ScopedRoute
{
    private readonly Dictionary<TriggerScope, ScopeLists> lists;

    private ScopedRoute(Dictionary<TriggerScope, ScopeLists> lists, bool complete)
    {
        this.lists = lists;
        Complete = complete;
        AloneWide = lists[TriggerScope.EachPipeline].Then(lists[TriggerScope.EachPublish]);
    }

    internal bool Complete { get; }

    internal ScopeLists AloneWide { get; }

    internal ScopeLists At(TriggerScope scope)
    {
        return lists[scope];
    }

    internal static ScopedRoute Of(MessageRoute route, PipelineDefinition definition, Envelope envelope)
    {
        bool complete = true;
        Dictionary<Type, Probe> probes = [];
        List<Type> bases = [.. definition.ValidatorBases, .. definition.HookBases];
        foreach(Type? type in route.Validators.Concat(route.BeforeHooks).Concat(route.AfterHooks).Distinct())
        {
            probes[type] = ProbeOf(type, envelope, definition.TriggerScope, ref complete) with
            {
                Message = MessageOf(type, bases) ?? route.Message,
            };
        }
        Dictionary<TriggerScope, ScopeLists> lists = [];
        foreach(TriggerScope scope in Enum.GetValues(typeof(TriggerScope)))
        {
            lists[scope] = new(At(route.Validators, probes, scope), At(route.BeforeHooks, probes, scope), At(route.AfterHooks, probes, scope));
        }
        return new(lists, complete);
    }

    private static Probe ProbeOf(Type type, Envelope envelope, TriggerScope? pipelineScope, ref bool complete)
    {
        try
        {
            IBehaviour behaviour = RunBehaviours.Resolve<IBehaviour>(type, envelope);
            return new(behaviour.Scope ?? pipelineScope ?? TriggerScope.EachHandler, behaviour.Priority, typeof(object));
        }
        catch(InvalidOperationException)
        {
            complete = false;
            return new(pipelineScope ?? TriggerScope.EachHandler, 0, typeof(object));
        }
    }

    private static List<ScopedType> At(IReadOnlyList<Type> types, Dictionary<Type, Probe> probes, TriggerScope scope)
    {
        return [.. types.Where(t => probes[t].Scope == scope)
            .Select(t => new ScopedType(t, probes[t].Priority, probes[t].Message))
            .OrderByDescending(s => s.Priority)];
    }

    private static Type? MessageOf(Type behaviour, IReadOnlyList<Type> bases)
    {
        return bases.Select(b => ClosedBase.Of(behaviour, b) ?? ClosedBase.InterfaceOf(behaviour, b))
            .OfType<Type>()
            .Select(closed => closed.GetGenericArguments()[0])
            .FirstOrDefault();
    }

    private sealed record Probe(TriggerScope Scope, int Priority, Type Message);
}
