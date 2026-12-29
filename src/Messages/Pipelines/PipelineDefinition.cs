using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Handlers;
using ABox.Messages.Messages;
using ABox.Messages.Pipelines.Filters;

namespace ABox.Messages.Pipelines;

internal sealed record PipelineDefinition(
    Type Message,
    IReadOnlyList<PipelineFilter> Filters,
    IReadOnlyList<Type> Handlers,
    IReadOnlyList<Type> HookBases,
    IReadOnlyList<Type> ValidatorBases,
    Type Runner)
{
    public bool AcrossScopes { get; init; }
    public int Priority { get; init; }
    public TriggerScope? TriggerScope { get; init; }
    public ThrowStop? ThrowStop { get; init; }
    public bool FromOriginal { get; init; }
    public bool Removed { get; init; }

    internal static PipelineDefinition Default()
    {
        return new(typeof(IMessage), [], [], [typeof(BeforeHook<>), typeof(AfterHook<>)], [typeof(Validator<>)], typeof(InlineRunner));
    }

    internal IReadOnlyList<Type> HandlerBases =>
        [.. Filters.Where(f => f.AppliesTo(typeof(IHandler))).Select(f => f.Base).OfType<Type>()];

    internal Acceptance Accepts(Type kind, Type behaviour)
    {
        return kind == typeof(IHandler) && IsListed(behaviour)
            ? Acceptance.Match
            : PipelineFilter.Of(Filters, kind, behaviour);
    }

    internal string FilterText => Filters.Count == 0 ? "no filter" : string.Join(", ", Filters.Select(f => f.Text));

    private bool IsListed(Type handler)
    {
        return Handlers.Contains(handler) || (handler.IsGenericType && Handlers.Contains(handler.GetGenericTypeDefinition()));
    }

    internal bool Takes(Type handler)
    {
        return Accepts(typeof(IHandler), handler) != Acceptance.Refuse;
    }

    internal bool Routes(Type message)
    {
        return !Removed && PipelineFilter.Of(Filters, typeof(IMessage), message) != Acceptance.Refuse;
    }

    internal bool SameTargetAs(PipelineDefinition other)
    {
        return other.Message == Message
            && !Filters.Any(f => f.Test is not null) && !other.Filters.Any(f => f.Test is not null)
            && Bases(Filters).SetEquals(Bases(other.Filters));
    }

    private static HashSet<PipelineFilter> Bases(IEnumerable<PipelineFilter> filters)
    {
        return [.. filters];
    }
}
