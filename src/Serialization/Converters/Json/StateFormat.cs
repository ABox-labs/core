using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace ABox.Serialization.Converters.Json;

public sealed class StateFormat: IFormat
{
    private static readonly JsonSerializerOptions options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { StateShape.Apply } },
    };

    private static readonly JsonFormat json = new(options, options);

    public JsonSerializerOptions ReadOptions => json.ReadOptions;

    public JsonSerializerOptions WriteOptions => json.WriteOptions;

    public JsonNode Read(object? content)
    {
        return json.Read(content);
    }

    public object Write(JsonNode? node)
    {
        return json.Write(node);
    }
}
