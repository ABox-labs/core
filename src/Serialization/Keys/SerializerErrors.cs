using ABox.Messages.Envelopes.Results;
using ABox.Messages.Messages;

namespace ABox.Serialization.Keys;

internal static class SerializerErrors
{
    public static Error NotFound(Type baseType, string? key, IEnumerable<string> keys)
    {
        return new(
            CodeOf(baseType, "not_found"),
            $"No {TypeKeys.BaseNameOf(baseType)} has the key '{key}'. "
            + $"The keys are: {string.Join(", ", keys.OrderBy(k => k, StringComparer.Ordinal))}.");
    }

    public static Error Ambiguous(Type baseType, string key, IEnumerable<Type> types)
    {
        return new(
            CodeOf(baseType, "ambiguous"),
            $"Two {TypeKeys.BaseNameOf(baseType)} types have the key '{key}': "
            + $"{string.Join(", ", types.Select(t => t.FullName))}.");
    }

    public static Error NotValid(string message)
    {
        return new("value.not_valid", message);
    }

    private static string CodeOf(Type baseType, string kind)
    {
        return $"{KebabCase.Of(TypeKeys.BaseNameOf(baseType))}.{kind}";
    }
}
