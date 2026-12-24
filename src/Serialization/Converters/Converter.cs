using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using ABox.Messages.Envelopes.Results;
using ABox.Serialization.Converters.Json;
using ABox.Serialization.Keys;

namespace ABox.Serialization.Converters;

public abstract class Converter
{
    internal abstract Type Base { get; }

    internal abstract Result<Type> TypeOf(SerializerContext context);

    internal abstract Result<object> Make(Type type, SerializerContext context);

    internal abstract JsonNode? NodeOf(object value, JsonSerializerOptions options);
}

public class Converter<TBase>: Converter
{
    private readonly ConcurrentDictionary<Type, IReadOnlyList<KeyedType>> keyed = new();

    internal override Type Base => typeof(TBase);

    internal override Result<Type> TypeOf(SerializerContext context)
    {
        try
        {
            return GetType(context);
        }
        catch(ArgumentException e)
        {
            return SerializerErrors.NotValid(e.Message);
        }
    }

    internal override Result<object> Make(Type type, SerializerContext context)
    {
        try
        {
            Result<JsonNode> values = GetValues(type, context);
            if(values.Error is { } notRead)
            {
                return notRead;
            }
            Result<TBase> bound = Bind(type, values.Value, context);
            return bound.Error is { } notBound ? notBound : bound.Value!;
        }
        catch(ArgumentException e)
        {
            return SerializerErrors.NotValid(e.Message);
        }
    }

    internal override JsonNode? NodeOf(object value, JsonSerializerOptions options)
    {
        return ToNode((TBase)value, options);
    }

    protected virtual Result<Type> GetType(SerializerContext context)
    {
        return context.Base is { IsAbstract: false, IsInterface: false }
            || context.Format.ReadOptions.Converters.Any(converter => converter.CanConvert(context.Base))
            ? context.Base
            : Find(context);
    }

    protected virtual Result<JsonNode> GetValues(Type type, SerializerContext context)
    {
        try
        {
            return context.Format.Read(context.Content);
        }
        catch(Exception e) when(e is JsonException or ArgumentException or FormatException)
        {
            return SerializerErrors.NotValid(e.Message);
        }
    }

    protected virtual Result<TBase> Bind(Type type, JsonNode values, SerializerContext context)
    {
        Result<object> bound = SerializerJson.Bind(type, values, context.Format.ReadOptions);
        return bound.Error is { } error ? error : (TBase)bound.Value;
    }

    protected virtual JsonNode? ToNode(TBase value, JsonSerializerOptions options)
    {
        return JsonSerializer.SerializeToNode(value, value!.GetType(), options);
    }

    protected virtual IEnumerable<Type> Candidates(SerializerContext context)
    {
        return context.Types.Declared.Where(context.Base.IsAssignableFrom);
    }

    protected virtual IEnumerable<string> KeysOf(Type type, SerializerContext context)
    {
        return TypeKeys.Of(type, context.Base, context.Types);
    }

    private Result<Type> Find(SerializerContext context)
    {
        IReadOnlyList<KeyedType> all = keyed.GetOrAdd(context.Base, _ => KeyedTypesOf(context));
        IReadOnlyList<KeyedType> accepted = context.Accepts is { } accepts ? [.. all.Where(k => accepts(k.Type))] : all;
        List<Type> types = accepted.Select(k => k.Type).Distinct().ToList();
        if(context.Key is null && types.Count == 1)
        {
            return types[0];
        }
        List<Type> found = accepted.Where(k => string.Equals(k.Key, context.Key, StringComparison.OrdinalIgnoreCase))
            .Select(k => k.Type)
            .Distinct()
            .ToList();
        return found.Count switch
        {
            1 => found[0],
            0 => SerializerErrors.NotFound(context.Base, context.Key, accepted.Select(k => k.Key).Distinct()),
            _ => SerializerErrors.Ambiguous(context.Base, context.Key!, found),
        };
    }

    private IReadOnlyList<KeyedType> KeyedTypesOf(SerializerContext context)
    {
        return [.. Candidates(context).SelectMany(type => KeysOf(type, context)
            .Distinct()
            .Select(key => new KeyedType(key, type)))];
    }

    private sealed record KeyedType(string Key, Type Type);
}
