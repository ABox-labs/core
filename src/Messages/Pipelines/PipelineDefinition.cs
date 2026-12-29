using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Handlers;
using ABox.Messages.Handlers.Lookup;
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

    internal static void CheckMessage(PipelineDefinition definition)
    {
        if(!MessageTypes.IsMessage(definition.Message))
        {
            throw new ArgumentException(
                $"{definition.Message.FullName} is not a message, so it has no pipeline on the bus. "
                + "A pipeline type implements IMessage, or it is an open generic message type, for example ICommand<>.");
        }
    }

    internal static void CheckTarget(PipelineDefinition definition, IEnumerable<PipelineDefinition> others)
    {
        if(others.Any(other => other.SameTargetAs(definition)))
        {
            throw new InvalidOperationException(
                $"Two pipelines are registered for {definition.Message.FullName} with the same filters, "
                + "so each behaviour of one matches the other in the same way. "
                + "Give the second pipeline a narrower message type, or other filters with Where or Filter. "
                + "AcrossScopes() is not a filter.");
        }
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
