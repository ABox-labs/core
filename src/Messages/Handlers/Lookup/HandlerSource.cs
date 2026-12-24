using System.Collections.Concurrent;
using ABox.TypeScan.Generics;

namespace ABox.Messages.Handlers.Lookup;

internal sealed class HandlerSource
{
    private readonly Dictionary<Type, List<Type>> closed = [];
    private readonly List<Type> open;
    private readonly ConcurrentDictionary<Type, IReadOnlyList<HandlerMatch>> matches = new();

    internal HandlerSource(IEnumerable<Type> handlers)
    {
        List<Type> all = [.. handlers.Distinct()];
        foreach(Type? handler in all.Where(h => !h.IsGenericTypeDefinition))
        {
            foreach(Type message in MessageTypes.OfHandler(handler))
            {
                if(!closed.TryGetValue(message, out List<Type>? list))
                {
                    closed[message] = list = [];
                }
                if(!list.Contains(handler))
                {
                    list.Add(handler);
                }
            }
        }
        open = [.. all.Where(h => h.IsGenericTypeDefinition)];
    }

    internal IEnumerable<Type> Closed => closed.Values.SelectMany(h => h).Distinct();

    internal IReadOnlyList<HandlerMatch> For(Type message)
    {
        return matches.GetOrAdd(message, Match);
    }

    internal IReadOnlyList<string> CloseFailures(Type message)
    {
        return [.. open
            .SelectMany(o => MessageTypes.OfHandler(o)
                .SelectMany(pattern => MessageTypes.CloseFailures(o, pattern, message)))
            .Distinct()];
    }

    internal static string? TieOf(IReadOnlyList<HandlerMatch> responders, Type message)
    {
        List<HandlerMatch> nearest = MessageTypes.NearestResponders(responders);
        return nearest.Count > 1
            ? $"{message.FullName} has two nearest responders: "
                + $"{nearest[0].Handler.FullName} for {nearest[0].Message.Name} "
                + $"and {nearest[1].Handler.FullName} for {nearest[1].Message.Name}. "
                + $"One responder gives the response. Add a responder for {message.Name}, or remove one of them."
            : null;
    }

    private IReadOnlyList<HandlerMatch> Match(Type message)
    {
        IEnumerable<HandlerMatch> found = closed
            .Where(entry => MessageTypes.Applies(entry.Key, message))
            .SelectMany(entry => entry.Value.Select(h => new HandlerMatch(entry.Key, h)))
            .Concat(open
                .SelectMany(o => MessageTypes.OfHandler(o)
                    .SelectMany(pattern => OpenGenerics.ForArgument(o, pattern, message)))
                .Distinct()
                .SelectMany(c => MessageTypes.OfHandler(c)
                    .Where(h => MessageTypes.Applies(h, message))
                    .Select(h => new HandlerMatch(h, c))));
        return [.. MessageTypes.NearestPerDefinition(
            MessageTypes.NearestFirst(found, r => r.Message),
            r => r.Handler,
            r => r.Message)];
    }
}
