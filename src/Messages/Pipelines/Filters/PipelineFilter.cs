using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Handlers;
using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Messages;

namespace ABox.Messages.Pipelines.Filters;

internal sealed record PipelineFilter(Type Kind, Type? Base, Func<Type, bool>? Test)
{
    internal static readonly IReadOnlyList<Type> BehaviourKinds =
        [typeof(IHandler), typeof(IValidator), typeof(IBeforeHook), typeof(IAfterHook)];

    internal bool AppliesTo(Type kind)
    {
        return Kind == kind || (Kind == typeof(IBehaviour) && kind != typeof(IMessage));
    }

    internal static Acceptance Of(IEnumerable<PipelineFilter> filters, Type kind, Type type)
    {
        List<PipelineFilter> own = [.. filters.Where(f => f.AppliesTo(kind))];
        if(own.Count == 0)
        {
            return Acceptance.Catch;
        }
        List<Type> bases = [.. own.Select(f => f.Base).OfType<Type>()];
        bool accepted = (bases.Count == 0 || bases.Exists(b => MessageTypes.DerivesFrom(type, b)))
            && own.Select(f => f.Test).OfType<Func<Type, bool>>().All(test => test(type));
        return accepted ? Acceptance.Match : Acceptance.Refuse;
    }

    internal string Text =>
        Base is { } type ? $"Where<{Kind.Name}>({TypeText.Of(type)})"
        : $"Filter<{Kind.Name}>";

    internal static Type CheckBase(Type kind, Type type)
    {
        return IsBaseOf(kind, type)
            ? type
            : throw new ArgumentException(
                $"{type.FullName} is not a filter type of the kind {kind.Name}. "
                + $"Use a type that implements {kind.Name}, a marker interface, a base class, "
                + $"or an open generic base of {kind.Name} with the message as its first type parameter{ShapeText(kind)}.",
                nameof(type));
    }

    private static bool IsBaseOf(Type kind, Type type)
    {
        return type.IsGenericTypeDefinition
            ? kind.IsAssignableFrom(type) && type.GetGenericArguments().Length <= MaxParameters(kind)
            : kind.IsAssignableFrom(type) || type.IsInterface || (type.IsClass && !type.IsSealed);
    }

    private static int MaxParameters(Type kind)
    {
        return kind == typeof(IValidator) || kind == typeof(IBeforeHook) ? 1 : 2;
    }

    private static string ShapeText(Type kind)
    {
        return MaxParameters(kind) == 1 ? ", and no other type parameter" : ", and at most one other type parameter, the response";
    }

    internal static Type CheckKind(Type kind)
    {
        return kind == typeof(IBehaviour) || kind == typeof(IMessage) || BehaviourKinds.Contains(kind)
            ? kind
            : throw new ArgumentException(
                $"{kind.FullName} is not a kind of a pipeline filter. "
                + "Use IBehaviour, IHandler, IValidator, IBeforeHook, IAfterHook or IMessage.",
                nameof(kind));
    }
}
