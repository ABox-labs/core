using ABox.Messages.Behaviours;
using ABox.Messages.Envelopes;
using ABox.TypeScan.Generics;

namespace ABox.Messages.Pipelines.Stages;

internal sealed class ScopedStages
{
    private readonly Dictionary<TriggerScope, StageLists> lists;

    private ScopedStages(Dictionary<TriggerScope, StageLists> lists, bool complete)
    {
        this.lists = lists;
        Complete = complete;
        AloneWide = lists[TriggerScope.EachPipeline].Then(lists[TriggerScope.EachMessage]);
    }

    internal bool Complete { get; }

    internal StageLists AloneWide { get; }

    internal StageLists At(TriggerScope scope)
    {
        return lists[scope];
    }

    internal static ScopedStages Of(MessageStages stages, PipelineDefinition definition, Envelope envelope)
    {
        bool complete = true;
        Dictionary<Type, Probe> probes = [];
        List<Type> bases = [.. definition.ValidatorBases, .. definition.HookBases];
        foreach(Type? type in stages.Validators.Concat(stages.BeforeHooks).Concat(stages.AfterHooks).Distinct())
        {
            probes[type] = ProbeOf(type, envelope, definition.TriggerScope, ref complete) with
            {
                Message = MessageOf(type, bases) ?? stages.Message,
            };
        }
        Dictionary<TriggerScope, StageLists> lists = [];
        foreach(TriggerScope scope in Enum.GetValues(typeof(TriggerScope)))
        {
            lists[scope] = new(At(stages.Validators, probes, scope), At(stages.BeforeHooks, probes, scope), At(stages.AfterHooks, probes, scope));
        }
        return new(lists, complete);
    }

    private static Probe ProbeOf(Type type, Envelope envelope, TriggerScope? pipelineScope, ref bool complete)
    {
        try
        {
            IBehaviour behaviour = StageBehaviours.Resolve<IBehaviour>(type, envelope);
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
