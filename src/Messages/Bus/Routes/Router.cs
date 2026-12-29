using System.Collections.Concurrent;
using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Pipelines;
using ABox.Types.Scan;
using Microsoft.Extensions.DependencyInjection;

namespace ABox.Messages.Bus.Routes;

internal sealed class Router
{
    private readonly ConcurrentDictionary<Type, Route> routes = new();
    private readonly ConcurrentDictionary<HandlerMatch, Pipeline> owners = new();
    private readonly HandlerSource handlers;
    private readonly PipelineDefaults defaults;

    internal Router(IServiceProvider services, IEnumerable<PipelineDefinition> definitions, PipelineDefaults defaults)
    {
        this.defaults = defaults;
        List<PipelineDefinition> all = [];
        foreach(PipelineDefinition definition in definitions)
        {
            PipelineDefinition.CheckMessage(definition);
            PipelineDefinition.CheckTarget(definition, all);
            all.Add(WithDefaults(definition));
        }
        Pipelines = [.. all.Select(definition => new Pipeline(definition, services))];
        Fallback = new Pipeline(WithDefaults(defaults.Fallback()), services);
        List<Type> listed = [.. all.SelectMany(definition => definition.Handlers)];
        listed.Where(handler => handler.IsGenericTypeDefinition).ToList().ForEach(MessageTypes.CheckOpenHandler);
        IEnumerable<Type> scanned = services.GetService<TypesOf>() is { } types ? MessageTypes.HandlersIn(types) : [];
        handlers = new HandlerSource([.. scanned.Concat(listed).Distinct()]);
    }

    internal IReadOnlyList<Pipeline> Pipelines { get; }

    internal Pipeline Fallback { get; }

    internal Route RouteOf(Type message)
    {
        return routes.GetOrAdd(message, type => Route.Of(type, handlers, OwnerOf, Pipelines, Fallback));
    }

    internal int PositionOf(Pipeline pipeline)
    {
        return Pipelines.TakeWhile(p => p != pipeline).Count();
    }

    internal RouteStep? StepAt(int position, Type message)
    {
        return RouteOf(message).Steps.FirstOrDefault(step => PositionOf(step.Pipeline) == position);
    }

    internal Pipeline OwnerOf(HandlerMatch handler)
    {
        return owners.GetOrAdd(handler, match => HandlerPlacement.OwnerOf(match.Handler, match.Message, Pipelines, Fallback));
    }

    private PipelineDefinition WithDefaults(PipelineDefinition definition)
    {
        return definition with { ThrowStop = definition.ThrowStop ?? defaults.ThrowStop };
    }
}
