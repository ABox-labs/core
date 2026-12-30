using System.Collections.Concurrent;

namespace ABox.Messages.Messages;

public class MessageKeys
{
    private const char Separator = '/';

    private readonly ConcurrentDictionary<Type, string> keys = new();

    public string Of(IMessage message)
    {
        return (message ?? throw new ArgumentNullException(nameof(message))).Key ?? keys.GetOrAdd(message.GetType(), KeyOf);
    }

    public static string NameOf(string key)
    {
        return key.Substring(key.LastIndexOf(Separator) + 1);
    }

    protected virtual string KeyOf(Type message)
    {
        return message.Namespace is { Length: > 0 } space
            ? $"{KebabCase.Of(space.Substring(space.LastIndexOf('.') + 1))}{Separator}{NameOf(message)}"
            : NameOf(message);
    }

    protected static string NameOf(Type message)
    {
        string kind = typeof(ICommand).IsAssignableFrom(message) ? "Command" : nameof(Message);
        return KebabCase.Of(message.Name.Length > kind.Length && message.Name.EndsWith(kind, StringComparison.Ordinal)
            ? message.Name.Substring(0, message.Name.Length - kind.Length)
            : message.Name);
    }
}
