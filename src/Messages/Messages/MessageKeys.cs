using System.Collections.Concurrent;
using System.Reflection;

namespace ABox.Messages.Messages;

public static class MessageKeys
{
    private const char Separator = '/';

    private static readonly ConcurrentDictionary<Type, string> keys = new();

    public static string Of(Type message)
    {
        return keys.GetOrAdd(message ?? throw new ArgumentNullException(nameof(message)), Make);
    }

    public static string NameOf(string key)
    {
        return key.Substring(key.LastIndexOf(Separator) + 1);
    }

    private static string Make(Type message)
    {
        string defaultKey = DefaultOf(message);
        return message.Assembly.GetCustomAttribute<KeyRuleAttribute>() is { } rule
            ? rule.KeyOf(message, defaultKey)
            : defaultKey;
    }

    private static string DefaultOf(Type message)
    {
        string name = KebabCase.Of(WithoutKind(message));
        return message.Namespace is { Length: > 0 } space
            ? $"{KebabCase.Of(space.Substring(space.LastIndexOf('.') + 1))}{Separator}{name}"
            : name;
    }

    private static string WithoutKind(Type message)
    {
        string kind = typeof(ICommand).IsAssignableFrom(message) ? "Command" : nameof(Message);
        return message.Name.Length > kind.Length && message.Name.EndsWith(kind, StringComparison.Ordinal)
            ? message.Name.Substring(0, message.Name.Length - kind.Length)
            : message.Name;
    }
}
