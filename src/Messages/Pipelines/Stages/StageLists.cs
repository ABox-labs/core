using ABox.Messages.Handlers.Lookup;

namespace ABox.Messages.Pipelines.Stages;

internal sealed record ScopedType(Type Type, int Priority, Type Message);

internal sealed record StageLists(
    IReadOnlyList<ScopedType> Validators, IReadOnlyList<ScopedType> BeforeHooks, IReadOnlyList<ScopedType> AfterHooks)
{
    internal static StageLists None { get; } = new([], [], []);

    internal StageLists And(StageLists other)
    {
        return new(Union(Validators, other.Validators), Union(BeforeHooks, other.BeforeHooks), Union(AfterHooks, other.AfterHooks));
    }

    internal StageLists Then(StageLists other)
    {
        return new(Append(Validators, other.Validators), Append(BeforeHooks, other.BeforeHooks), Append(AfterHooks, other.AfterHooks));
    }

    private static List<ScopedType> Append(IReadOnlyList<ScopedType> first, IReadOnlyList<ScopedType> second)
    {
        return [.. first.Concat(second.Where(s => !first.Any(f => f.Type == s.Type))).OrderByDescending(s => s.Priority)];
    }

    private static List<ScopedType> Union(IReadOnlyList<ScopedType> first, IReadOnlyList<ScopedType> second)
    {
        List<ScopedType> all = [.. first.Concat(second.Where(s => !first.Any(f => f.Type == s.Type)))];
        return [.. all
            .OrderByDescending(s => s.Priority)
            .ThenByDescending(s => MessageTypes.Nearness(s.Message, all.Select(other => other.Message)))];
    }
}
