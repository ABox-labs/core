using ABox.Messages.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Messages.Handlers;

internal sealed class RunBehaviours
{
    private RunBehaviours(List<IValidation> validators, List<IBeforeCall> beforeHooks, List<IAfterCall> afterHooks)
    {
        Validators = validators;
        BeforeHooks = beforeHooks;
        AfterHooks = afterHooks;
    }

    internal IReadOnlyList<IValidation> Validators { get; }

    internal IReadOnlyList<IBeforeCall> BeforeHooks { get; }

    internal IReadOnlyList<IAfterCall> AfterHooks { get; }

    internal static RunBehaviours Of(ScopeLists lists, Envelope envelope, Action<IReadOnlyList<IAfterCall>> madeAfterHooks)
    {
        List<IAfterCall> afterHooks = Make<IAfterCall>(lists.AfterHooks, envelope);
        madeAfterHooks(afterHooks);
        return new(Make<IValidation>(lists.Validators, envelope), Make<IBeforeCall>(lists.BeforeHooks, envelope), afterHooks);
    }

    internal static List<T> HighestFirst<T>(IEnumerable<T> behaviours) where T : IBehaviour
    {
        return [.. behaviours.OrderByDescending(b => b.Priority)];
    }

    internal static T Resolve<T>(Type type, Envelope envelope)
    {
        return (T)ActivatorUtilities.GetServiceOrCreateInstance(envelope.Services, type);
    }

    private static List<T> Make<T>(IReadOnlyList<ScopedType> types, Envelope envelope)
    {
        return [.. types.Select(t => Resolve<T>(t.Type, envelope))];
    }
}
