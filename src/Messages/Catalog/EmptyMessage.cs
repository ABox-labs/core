using System.Reflection;
using System.Runtime.Serialization;
using ABox.Messages.Messages;

namespace ABox.Messages.Catalog;

internal static class EmptyMessage
{
    private const string EffectField = $"<{nameof(IMessage.Effect)}>k__BackingField";

    internal static IMessage Of(Type message)
    {
        IMessage empty = (IMessage)FormatterServices.GetUninitializedObject(message);
        return HasStoredEffect(message)
            ? throw new InvalidOperationException(
                $"The Effect of {message.FullName} depends on the data of the message, so the catalog cannot read it. "
                + "Write it as an expression with a fixed value: Effect => ...;")
            : empty;
    }

    private static bool HasStoredEffect(Type message)
    {
        for(Type? type = message; type is not null; type = type.BaseType)
        {
            if(type.GetField(EffectField, BindingFlags.NonPublic | BindingFlags.Instance) is not null)
            {
                return true;
            }
        }
        return false;
    }
}
