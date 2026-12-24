using ABox.Messages.Behaviours;
using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Envelopes;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Messages.Pipelines.Stages;

internal sealed class StageBehaviours
{
    private StageBehaviours(List<IValidator> validators, List<IBeforeHook> beforeHooks, List<IAfterHook> afterHooks)
    {
        Validators = validators;
        BeforeHooks = beforeHooks;
        AfterHooks = afterHooks;
    }

    internal IReadOnlyList<IValidator> Validators { get; }

    internal IReadOnlyList<IBeforeHook> BeforeHooks { get; }

    internal IReadOnlyList<IAfterHook> AfterHooks { get; }

    internal static StageBehaviours Of(StageLists lists, Envelope envelope, Action<IReadOnlyList<IAfterHook>> madeAfterHooks)
    {
        List<IAfterHook> afterHooks = Make<IAfterHook>(lists.AfterHooks, envelope);
        madeAfterHooks(afterHooks);
        return new(Make<IValidator>(lists.Validators, envelope), Make<IBeforeHook>(lists.BeforeHooks, envelope), afterHooks);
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
