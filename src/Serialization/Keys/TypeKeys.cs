using System.Reflection;
using ABox.Messages.Messages;
using ABox.TypeScan.Types;

namespace ABox.Serialization.Keys;

internal static class TypeKeys
{
    private const string GroupMember = "Group";
    private const string NameMember = "Name";
    private const BindingFlags Statics = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;

    public static IReadOnlyList<string> Of(Type type, Type baseType, TypesOf types)
    {
        string name = NameOf(type, baseType);
        return [$"{GroupOf(type, types)}/{name}", name];
    }

    public static string NameOf(Type type, Type baseType)
    {
        if(StaticText(type, NameMember) is { } name)
        {
            return name;
        }
        string suffix = BaseNameOf(baseType);
        return KebabCase.Of(type.Name.Length > suffix.Length && type.Name.EndsWith(suffix, StringComparison.Ordinal)
            ? type.Name.Substring(0, type.Name.Length - suffix.Length)
            : type.Name);
    }

    public static string GroupOf(Type type, TypesOf types)
    {
        if(StaticText(type, GroupMember) is { } group)
        {
            return group;
        }
        string space = type.Namespace ?? "";
        string root = types.Scope.Namespaces
            .Where(name => space == name || space.StartsWith(name + ".", StringComparison.Ordinal))
            .OrderByDescending(name => name.Length)
            .FirstOrDefault();
        return KebabCase.Of(LastPart(root ?? space, type.Name));
    }

    private static string LastPart(string name, string fallback)
    {
        return name.Length == 0 ? fallback : name.Substring(name.LastIndexOf('.') + 1);
    }

    public static string BaseNameOf(Type baseType)
    {
        string name = baseType.Name;
        int tick = name.IndexOf('`');
        name = tick < 0 ? name : name.Substring(0, tick);
        return name.Length > 1 && name[0] == 'I' && char.IsUpper(name[1]) ? name.Substring(1) : name;
    }

    private static string? StaticText(Type type, string member)
    {
        return type.GetProperty(member, Statics) is { } property && property.GetValue(null) is string text ? text : null;
    }
}
