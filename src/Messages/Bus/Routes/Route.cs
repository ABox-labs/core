using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Pipelines;

namespace ABox.Messages.Bus.Routes;

internal sealed class Route
{
    private Route(IReadOnlyList<RouteStep> steps, string? noHandler, string? tie)
    {
        Steps = steps;
        NoHandler = noHandler;
        Tie = tie;
    }

    internal IReadOnlyList<RouteStep> Steps { get; }

    internal string? NoHandler { get; }

    internal string? Tie { get; }

    internal static Route Of(
        Type message, HandlerSource source, Func<HandlerMatch, Pipeline> ownerOf, IReadOnlyList<Pipeline> created, Pipeline fallback)
    {
        HandlerChoice choice = HandlerChoice.Of(message, source);
        if(choice.Tie is not null || choice.NoHandler is not null)
        {
            return new([], choice.NoHandler, choice.Tie);
        }
        List<Placement> placed = choice.Handlers
            .Select(h => new Placement(ownerOf(h), h))
            .Where(p => p.Pipeline.Definition.Routes(message))
            .ToList();
        if(placed.Exists(p => p.Pipeline != fallback))
        {
            placed = [.. placed.Where(p => p.Pipeline != fallback || p.Handler == choice.Responder)];
        }
        if(placed.Count == 0 || (choice.Responder is not null && !placed.Exists(p => p.Handler == choice.Responder)))
        {
            List<HandlerMatch> orphans = fallback.Definition.Removed
                ? [.. choice.Handlers.Where(h => ownerOf(h) == fallback && (choice.Responder is null || h == choice.Responder))]
                : [];
            return new([], orphans.Count > 0 ? NoPipelineText(message, orphans) : HandlerChoice.NoHandlerText(message, source), null);
        }
        List<Pipeline> reached = [.. placed.Select(p => p.Pipeline).Distinct()];
        List<RouteStep> steps = reached
            .OrderBy(p => p == fallback)
            .ThenByDescending(p => p.Definition.Priority)
            .ThenByDescending(p => MessageTypes.Nearness(p.Message, reached.Select(o => o.Message)))
            .ThenBy(p => IndexOf(created, p))
            .Select(p => new RouteStep(
                p,
                [.. placed.Where(h => h.Pipeline == p).Select(h => h.Handler)],
                placed.Find(h => h.Pipeline == p && h.Handler == choice.Responder)?.Handler))
            .ToList();
        return new(steps, null, null);
    }

    private static string NoPipelineText(Type message, IReadOnlyList<HandlerMatch> found)
    {
        string name = TypeText.Of(message);
        return $"{message.FullName} has the handlers {string.Join(", ", found.Select(h => h.Handler.Name).Distinct())}, "
            + "but no pipeline takes them, and the bus has no default pipeline. "
            + $"Add new PipelineBuilder<{name}>(), or remove services.WithoutDefaultPipeline().";
    }

    private static int IndexOf(IReadOnlyList<Pipeline> created, Pipeline pipeline)
    {
        for(int i = 0; i < created.Count; i++)
        {
            if(created[i] == pipeline)
            {
                return i;
            }
        }
        return created.Count;
    }

    private sealed record Placement(Pipeline Pipeline, HandlerMatch Handler);
}
