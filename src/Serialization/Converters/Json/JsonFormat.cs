using System.Text.Json;
using System.Text.Json.Nodes;

namespace ABox.Serialization.Converters.Json;

public sealed class JsonFormat(JsonSerializerOptions? readOptions = null, JsonSerializerOptions? writeOptions = null)
    : IFormat
{
    private const string CarriageReturn = "\r\n";
    private const string LineFeed = "\n";

    public JsonSerializerOptions ReadOptions { get; } = readOptions ?? SerializerJson.Options;

    public JsonSerializerOptions WriteOptions { get; } = writeOptions ?? SerializerJson.WriteOptions;

    public JsonNode Read(object? content)
    {
        return content switch
        {
            null => new JsonObject(),
            JsonNode node => node,
            string text => JsonNode.Parse(text) ?? new JsonObject(),
            _ => throw new ArgumentException($"JSON content is text or a JsonNode, not {content.GetType().Name}."),
        };
    }

    public object Write(JsonNode? node)
    {
        return (node?.ToJsonString(WriteOptions) ?? "null").Replace(CarriageReturn, LineFeed) + LineFeed;
    }
}
