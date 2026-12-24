using System.Collections.Concurrent;
using System.Text.Json;
using ABox.Messages.Envelopes.Results;
using ABox.Serialization.Converters.Json;
using ABox.TypeScan.Types;

namespace ABox.Serialization.Converters;

internal sealed class Serializer(TypesOf types, IEnumerable<Converter> converters, IEnumerable<IFormat> formats): ISerializer
{
    private readonly IReadOnlyList<Converter> converters = [.. converters];
    private readonly IReadOnlyList<IFormat> formats = [.. formats];
    private readonly ConcurrentDictionary<Type, Converter> byType = new();

    internal TypesOf Types => types;

    public Result<T> From<T, TFormat>(object? content, Func<Type, bool>? accepts = null) where TFormat : IFormat
    {
        SerializerContext context = new SerializerContext(typeof(T), types, Format<TFormat>())
        {
            Content = content,
            Accepts = accepts,
        };
        if(content is Serialized serialized)
        {
            context.Key = serialized.Key;
            context.Content = serialized.Content;
        }
        Result<Type> type = ConverterOf(typeof(T)).TypeOf(context);
        if(type.Error is { } notFound)
        {
            return notFound;
        }
        Result<object> made = ConverterOf(type.Value).Make(type.Value, context);
        return made.Error is { } error ? error : (T)made.Value;
    }

    public object To<T, TFormat>(T value) where TFormat : IFormat
    {
        IFormat format = Format<TFormat>();
        return format.Write(JsonSerializer.SerializeToNode(value, typeof(T), format.WriteOptions));
    }

    public Result<Type> Find<T>(string? key, Func<Type, bool>? accepts = null)
    {
        return ConverterOf(typeof(T)).TypeOf(
            new SerializerContext(typeof(T), types, Format<JsonFormat>()) { Key = key, Accepts = accepts });
    }

    internal Converter? CustomOf(Type type)
    {
        return ConverterOf(type) is var found && converters.Contains(found) ? found : null;
    }

    private Converter ConverterOf(Type type)
    {
        return byType.GetOrAdd(type, Choose);
    }

    private Converter Choose(Type type)
    {
        List<Converter> matches = converters.Where(converter => converter.Base.IsAssignableFrom(type)).ToList();
        return matches
            .OrderByDescending(converter => matches.Count(other => other.Base.IsAssignableFrom(converter.Base)))
            .FirstOrDefault()
            ?? (Converter)Activator.CreateInstance(typeof(Converter<>).MakeGenericType(type))!;
    }

    private IFormat Format<TFormat>() where TFormat : IFormat
    {
        return formats.OfType<TFormat>().Last();
    }
}
