namespace ABox.Messages.Messages;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class MessageKeyAttribute(string key): Attribute
{
    public string Key { get; } = string.IsNullOrWhiteSpace(key)
        ? throw new ArgumentException("The key of a message has no text.", nameof(key))
        : key;
}
