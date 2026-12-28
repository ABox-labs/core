namespace ABox.Types.Generics;

[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface | AttributeTargets.Assembly,
    AllowMultiple = true)]
public sealed class AutoCloseAttribute: Attribute
{
    public AutoCloseAttribute()
    {
    }

    public AutoCloseAttribute(Type type)
    {
        Type = type ?? throw new ArgumentNullException(nameof(type));
    }

    public Type? Type { get; }
}
