using System.Reflection;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace ABox.Serialization.Converters.Json;

internal static class StateShape
{
    private const BindingFlags Declared =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    public static void Apply(JsonTypeInfo info)
    {
        if(info.Kind != JsonTypeInfoKind.Object)
        {
            return;
        }
        RequireConcrete(info);
        KeepState(info);
        RequireAllFields(info);
        UseConstructor(info);
    }

    private static void RequireConcrete(JsonTypeInfo info)
    {
        if(info.Type.IsAbstract && info.PolymorphismOptions is null)
        {
            throw NotSaved(info.Type, "is abstract, so the text cannot tell its real type. Use the real type.");
        }
    }

    private static void KeepState(JsonTypeInfo info)
    {
        foreach(JsonPropertyInfo property in info.Properties.ToList())
        {
            if(property.AttributeProvider is not PropertyInfo member || property.Set is not null || IsIgnored(member))
            {
                continue;
            }
            property.Set = SetterOf(member);
            if(property.Set is null)
            {
                info.Properties.Remove(property);
            }
        }
    }

    private static void RequireAllFields(JsonTypeInfo info)
    {
        HashSet<string> saved = [.. MembersOf(info).Select(BackingNameOf)];
        for(Type? type = info.Type; type is not null && type != typeof(object); type = type.BaseType)
        {
            foreach(FieldInfo field in type.GetFields(Declared))
            {
                if(!saved.Contains(field.Name) && !field.IsNotSerialized && !IsIgnoredBacking(field))
                {
                    throw NotSaved(info.Type,
                        $"has the field '{field.Name}', and no saved property covers it. Use a property with a setter, which can be private.");
                }
            }
        }
    }

    private static void UseConstructor(JsonTypeInfo info)
    {
        ConstructorInfo[] constructors = info.Type.GetConstructors();
        if(info.CreateObject is not null || constructors.Any(HasAttribute) || info.Type.IsAbstract)
        {
            return;
        }
        if(constructors.Length == 1)
        {
            RequireParameters(info, constructors[0]);
            return;
        }
        ConstructorInfo empty = info.Type.GetConstructors(Declared).FirstOrDefault(c => c.GetParameters().Length == 0)
            ?? throw NotSaved(info.Type, "needs one public constructor, or a constructor with no parameters, which can be private.");
        info.CreateObject = () => empty.Invoke(null);
    }

    private static void RequireParameters(JsonTypeInfo info, ConstructorInfo constructor)
    {
        HashSet<string> names = new(MembersOf(info).Select(member => member.Name), StringComparer.OrdinalIgnoreCase);
        if(constructor.GetParameters().FirstOrDefault(parameter => !names.Contains(parameter.Name!)) is { } unknown)
        {
            throw NotSaved(info.Type, $"has the constructor parameter '{unknown.Name}', and no saved property has that name.");
        }
    }

    private static Action<object, object?>? SetterOf(PropertyInfo member)
    {
        PropertyInfo own = member.DeclaringType!.GetProperty(member.Name, Declared)!;
        if(own.GetSetMethod(nonPublic: true) is { } setter)
        {
            return (target, value) => setter.Invoke(target, [value]);
        }
        return member.DeclaringType.GetField(BackingNameOf(member), Declared) is { } field ? field.SetValue : null;
    }

    private static IEnumerable<PropertyInfo> MembersOf(JsonTypeInfo info)
    {
        return info.Properties.Select(property => property.AttributeProvider).OfType<PropertyInfo>();
    }

    private static string BackingNameOf(PropertyInfo member)
    {
        return $"<{member.Name}>k__BackingField";
    }

    private static bool IsIgnoredBacking(FieldInfo field)
    {
        return field.DeclaringType!.GetProperties(Declared).Any(member => BackingNameOf(member) == field.Name && IsIgnored(member));
    }

    private static bool IsIgnored(PropertyInfo member)
    {
        return member.GetCustomAttribute<JsonIgnoreAttribute>() is { Condition: JsonIgnoreCondition.Always };
    }

    private static bool HasAttribute(ConstructorInfo constructor)
    {
        return constructor.IsDefined(typeof(JsonConstructorAttribute), inherit: false);
    }

    private static InvalidDataException NotSaved(Type type, string reason)
    {
        return new InvalidDataException($"{type.Name} cannot be saved: it {reason}");
    }
}
