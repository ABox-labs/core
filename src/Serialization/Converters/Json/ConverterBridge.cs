using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ABox.Messages.Envelopes.Results;

namespace ABox.Serialization.Converters.Json;

internal sealed class ConverterBridge(Serializer serializer, ConverterBridge? root = null, Type? except = null)
    : JsonConverterFactory
{
    private readonly ConcurrentDictionary<Type, JsonSerializerOptions> optionsOf = new();
    private JsonSerializerOptions? outer;

    private ConverterBridge Root => root ?? this;

    private Serializer Serializer => serializer;

    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert != except && serializer.CustomOf(typeToConvert) is not null;
    }

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        return (JsonConverter)Activator.CreateInstance(typeof(Field<>).MakeGenericType(typeToConvert), serializer)!;
    }

    internal static JsonSerializerOptions Except(Type type, JsonSerializerOptions options)
    {
        return options.Converters.OfType<ConverterBridge>().FirstOrDefault() is { } bridge
            && bridge.Serializer.CustomOf(type) is not null
            ? bridge.Root.OptionsFor(type, options)
            : options;
    }

    private JsonSerializerOptions OptionsFor(Type type, JsonSerializerOptions options)
    {
        outer ??= options;
        return optionsOf.GetOrAdd(type, _ =>
        {
            JsonSerializerOptions copy = new JsonSerializerOptions(outer);
            copy.Converters.Remove(this);
            copy.Converters.Insert(0, new ConverterBridge(serializer, this, type));
            return copy;
        });
    }

    private sealed class Field<T>(Serializer serializer): JsonConverter<T>
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            Converter converter = serializer.CustomOf(typeToConvert)!;
            SerializerContext context = new SerializerContext(typeToConvert, serializer.Types, new JsonFormat(options, options))
            {
                Content = JsonNode.Parse(ref reader),
            };
            Result<Type> type = converter.TypeOf(context);
            Result<object> bound = type.Error is { } notFound ? notFound : converter.Make(type.Value, context);
            return bound.Error is { } error ? throw new JsonException(error.Message) : (T)bound.Value;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            Converter converter = serializer.CustomOf(value!.GetType())!;
            JsonNode? node = converter.NodeOf(value, Except(value.GetType(), options));
            if(node is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                node.WriteTo(writer, options);
            }
        }
    }
}
