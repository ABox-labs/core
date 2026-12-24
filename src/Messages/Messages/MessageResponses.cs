using System.Collections.Concurrent;

namespace ABox.Messages.Messages;

internal static class MessageResponses
{
    private static readonly ConcurrentDictionary<Type, bool> hasResponse = new();

    internal static bool HasResponse(Type message)
    {
        return hasResponse.GetOrAdd(message, type => ResponseOf(type) is not null);
    }

    internal static Type? ResponseOf(Type message)
    {
        List<Type> responses = TypeLineage.Of(message)
            .Where(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IMessage<>))
            .Select(t => t.GetGenericArguments()[0])
            .Distinct()
            .ToList();
        return responses.Count switch
        {
            1 => responses[0],
            0 => null,
            _ => throw new InvalidOperationException(
                $"{message.FullName} is a message with {responses.Count} responses: "
                + string.Join(", ", responses.Select(r => r.Name)) + ". A message implements IMessage<TResponse> one time."),
        };
    }
}
