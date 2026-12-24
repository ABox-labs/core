using ABox.Messages.Behaviours.Hooks;
using ABox.Messages.Behaviours.Validators;
using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Pipelines;
using ABox.Messages.Pipelines.Filters;
using ABox.TypeScan.Generics;
using ABox.TypeScan.Types;
using ABox.TypeScan.Types.Implementations;

namespace ABox.Messages.Bus.Diagnostics;

internal sealed class OrphanBehaviours(TypesOf types, IReadOnlyList<Pipeline> pipelines, IReadOnlyList<Type> known)
{
    private const string KeepDefault = "- To keep the default pipeline: remove services.WithoutDefaultPipeline().";

    private static readonly Type[] defaultBases = [typeof(Validator<>), typeof(BeforeHook<>), typeof(AfterHook<>)];

    internal IEnumerable<string> Hooks()
    {
        return [.. Found().Where(found => !IsAccepted(found)).Select(HookText)];
    }

    internal static string HandlerText(Type handler, Type message)
    {
        string name = TypeText.Of(message);
        return $"{handler.FullName} is a handler of {name}, and no pipeline takes it, "
            + "and the bus has no default pipeline, so it never runs." + Environment.NewLine
            + "Do one of these:" + Environment.NewLine
            + $"- To give {name} its own pipeline: add new PipelineBuilder<{name}>()." + Environment.NewLine
            + KeepDefault;
    }

    private IEnumerable<ServiceImplementation> Found()
    {
        return defaultBases.Concat(pipelines.SelectMany(p => BasesOf(p.Definition))).Distinct()
            .SelectMany(types.Of)
            .Where(found => !found.Implementation.IsGenericTypeDefinition && types.Scope.InNamespaces(found.Implementation))
            .GroupBy(found => found.Implementation)
            .Select(group => group.First());
    }

    private static IEnumerable<Type> BasesOf(PipelineDefinition definition)
    {
        return definition.ValidatorBases.Concat(definition.HookBases);
    }

    private bool IsAccepted(ServiceImplementation found)
    {
        return pipelines.Any(p => BasesOf(p.Definition).Any(b => Closed(found.Implementation, b) is { } closed
            && KindsOf(found.Implementation).Any(kind => p.Definition.Accepts(kind, found.Implementation) != Acceptance.Refuse)
            && Meets(closed.GetGenericArguments()[0], p.Message)));
    }

    private static Type? Closed(Type implementation, Type behaviourBase)
    {
        return ClosedBase.Of(implementation, behaviourBase) ?? ClosedBase.InterfaceOf(implementation, behaviourBase);
    }

    private static IEnumerable<Type> KindsOf(Type implementation)
    {
        return new[] { typeof(IValidator), typeof(IBeforeHook), typeof(IAfterHook) }.Where(kind => kind.IsAssignableFrom(implementation));
    }

    private static Type KindOf(Type implementation)
    {
        return typeof(IValidator).IsAssignableFrom(implementation) ? typeof(IValidator)
            : typeof(IBeforeHook).IsAssignableFrom(implementation) ? typeof(IBeforeHook)
            : typeof(IAfterHook);
    }

    private bool Meets(Type message, Type pipelineMessage)
    {
        return MessageTypes.Reaches(message, pipelineMessage)
            || MessageTypes.Reaches(pipelineMessage, message)
            || known.Any(m => MessageTypes.Reaches(m, message) && MessageTypes.Reaches(m, pipelineMessage));
    }

    private static string HookText(ServiceImplementation found)
    {
        Type kind = KindOf(found.Implementation);
        string name = TypeText.Of(found.Service.GetGenericArguments()[0]);
        string text = $"{found.Implementation.FullName} is {KindText(kind)} of {name}, and no pipeline accepts it, "
            + "and the bus has no default pipeline, so it never runs." + Environment.NewLine
            + "Do one of these:" + Environment.NewLine
            + $"- To give {name} its own pipeline: add new PipelineBuilder<{name}>(), "
            + "and handle the message with a handler." + Environment.NewLine
            + $"- To run it in a pipeline that refuses it: make the Where or Filter of that pipeline accept {found.Implementation.Name}."
            + Environment.NewLine
            + $"- To run it in a pipeline of a wider type: make it {KindText(kind)} of that wider type." + Environment.NewLine;
        return text + KeepDefault;
    }

    private static string KindText(Type kind)
    {
        return kind == typeof(IValidator) ? "a validator" : kind == typeof(IBeforeHook) ? "a before hook" : "an after hook";
    }
}
