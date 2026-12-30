using ABox.Messages.Envelopes.Results;
using ABox.Messages.Handlers.Lookup;
using ABox.Messages.Messages;
using ABox.Types.Scan;

namespace ABox.Messages.Catalog;

public sealed class MessageCatalog
{
    private const string NotFoundCode = "message.not_found";

    private readonly Dictionary<string, MessageEntry> byKey = new(StringComparer.OrdinalIgnoreCase);

    internal MessageCatalog(TypesOf? types, MessageKeys keys)
    {
        List<Type> handled = types is null ? [] : [.. MessageTypes.HandledIn(types)];
        All = types is null ? [] : [.. MessageTypes.MessagesIn(types).Select(message => EntryOf(message, handled, keys))];
        foreach(MessageEntry entry in All)
        {
            if(byKey.TryGetValue(entry.Key, out MessageEntry? other))
            {
                throw new InvalidOperationException(
                    $"Two messages have the key '{entry.Key}': {other.Message.FullName} and {entry.Message.FullName}. "
                    + $"Rename one of them, or replace the service {nameof(MessageKeys)}.");
            }
            byKey[entry.Key] = entry;
        }
    }

    public IReadOnlyList<MessageEntry> All { get; }

    public IEnumerable<MessageEntry> Of<TKind>()
    {
        return All.Where(entry => typeof(TKind).IsAssignableFrom(entry.Message));
    }

    public Result<MessageEntry> Find(string key)
    {
        return byKey.TryGetValue(key ?? throw new ArgumentNullException(nameof(key)), out MessageEntry? entry)
            ? entry
            : new Error(
                NotFoundCode,
                $"No message has the key '{key}'. The keys are: {string.Join(", ", byKey.Keys.OrderBy(k => k, StringComparer.Ordinal))}.");
    }

    private static MessageEntry EntryOf(Type message, List<Type> handled, MessageKeys keys)
    {
        IMessage empty = EmptyMessage.Of(message);
        bool hasHandler = handled.Exists(type => MessageTypes.Reaches(message, type));
        return new(keys.Of(message), empty.Effect, message, MessageResponses.ResponseOf(message), hasHandler);
    }
}
