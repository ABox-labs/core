using System.Reflection;
using System.Runtime.Serialization;
using ABox.Messages.Messages;

namespace ABox.Messages.Catalog;

internal static class EmptyMessage
{
    internal static IMessage Of(Type message)
    {
        IMessage empty = (IMessage)FormatterServices.GetUninitializedObject(message);
        if(IsStored(message, nameof(IMessage.Key)) || !HasFixedKey(message, empty))
        {
            throw NotFixed(message, nameof(IMessage.Key));
        }
        if(IsStored(message, nameof(IMessage.Effect)))
        {
            throw NotFixed(message, nameof(IMessage.Effect));
        }
        return empty;
    }

    private static bool HasFixedKey(Type message, IMessage empty)
    {
        try
        {
            return empty.Key is { } key
                ? key.Length > 0
                : message.GetProperty(nameof(IMessage.Key))?.DeclaringType == typeof(Message);
        }
        catch(NullReferenceException)
        {
            return false;
        }
    }

    private static bool IsStored(Type message, string property)
    {
        for(Type? type = message; type is not null; type = type.BaseType)
        {
            if(type.GetField($"<{property}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance) is not null)
            {
                return true;
            }
        }
        return false;
    }

    private static InvalidOperationException NotFixed(Type message, string property)
    {
        return new(
            $"The {property} of {message.FullName} depends on the data of the message, so the catalog cannot read it. "
            + $"Write it as an expression with a fixed value: {property} => ...;");
    }
}
