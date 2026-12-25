using System.Reflection;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace ABox.Serialization.Converters.Json;

internal static class PrivateState
{
    private const BindingFlags Declared =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    public static void Allow(JsonTypeInfo info)
    {
        if(info.Kind != JsonTypeInfoKind.Object)
        {
            return;
        }
        UsePrivateConstructor(info);
        foreach(JsonPropertyInfo property in info.Properties)
        {
            if(property.Set is null && property.AttributeProvider is PropertyInfo member && !member.IsDefined(typeof(JsonIgnoreAttribute)))
            {
                property.Set = SetterOf(member);
            }
        }
    }

    private static void UsePrivateConstructor(JsonTypeInfo info)
    {
        if(info.CreateObject is null
            && !info.Type.IsAbstract
            && info.Type.GetConstructors().Length == 0
            && info.Type.GetConstructor(Declared, null, Type.EmptyTypes, null) is { } constructor)
        {
            info.CreateObject = () => constructor.Invoke(null);
        }
    }

    private static Action<object, object?>? SetterOf(PropertyInfo member)
    {
        Type owner = member.DeclaringType!;
        if(owner.GetProperty(member.Name, Declared)?.GetSetMethod(nonPublic: true) is { } setter)
        {
            return (target, value) => setter.Invoke(target, [value]);
        }
        return owner.GetField($"<{member.Name}>k__BackingField", Declared) is { } field ? field.SetValue : null;
    }
}
