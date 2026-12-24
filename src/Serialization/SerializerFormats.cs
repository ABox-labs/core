using ABox.Messages.Envelopes.Results;
using ABox.Serialization.Converters;
using ABox.Serialization.Converters.Json;

namespace ABox.Serialization;

public static class SerializerFormats
{
    public static Result<T> FromJson<T>(
        this ISerializer serializer, object? content, Func<Type, bool>? accepts = null)
    {
        return serializer.From<T, JsonFormat>(content, accepts);
    }

    public static string ToJson<T>(this ISerializer serializer, T value)
    {
        return (string)serializer.To<T, JsonFormat>(value);
    }
}
