using ABox.Messages.Handlers;
using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Pipelines;
using ABox.Messages.Pipelines.Filters;

namespace ABox.Messages.Bus.Routes;

internal static class HandlerPlacement
{
    internal static Pipeline OwnerOf(Type handler, Type message, IReadOnlyList<Pipeline> pipelines, Pipeline fallback)
    {
        List<Pipeline> candidates = [.. pipelines
            .Where(p => MessageTypes.Reaches(message, p.Message) && p.Definition.Takes(handler))];
        List<Pipeline> left = MessageTypes.NearestOwners(candidates, p => p.Message);
        left = Prefer(left, p => p.Definition.Accepts(typeof(IHandler), handler) == Acceptance.Match);
        return left.Count switch
        {
            0 => fallback,
            1 => left[0],
            _ => throw Tie(handler, message, left, pipelines),
        };
    }

    private static List<Pipeline> Prefer(List<Pipeline> left, Func<Pipeline, bool> better)
    {
        if(left.Count < 2)
        {
            return left;
        }
        List<Pipeline> preferred = [.. left.Where(better)];
        return preferred.Count > 0 ? preferred : left;
    }

    private static InvalidOperationException Tie(Type handler, Type message, List<Pipeline> left, IReadOnlyList<Pipeline> pipelines)
    {
        string name = TypeText.Of(message);
        string refuse = "make all but one of these pipelines refuse it with Where or Filter.";
        string fix = left.TrueForAll(p => p.Message == message)
            ? char.ToUpperInvariant(refuse[0]) + refuse.Substring(1)
            : $"Add new PipelineBuilder<{name}>(), or {refuse}";
        string tied = string.Join("; ", left.Select(p =>
            $"pipeline {pipelines.ToList().IndexOf(p) + 1} of {TypeText.Of(p.Message)} ({p.Definition.FilterText})"));
        return new($"{handler.FullName} matches {left.Count} pipelines: {tied}. "
            + $"So it has no one pipeline for {name}. {fix}");
    }
}
