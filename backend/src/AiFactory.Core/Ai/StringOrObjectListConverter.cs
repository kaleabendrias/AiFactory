using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiFactory.Core.Ai;

/// <summary>
/// Accepts an array whose elements may be strings OR objects/scalars.
/// Strings pass through; non-strings are stringified (objects → compact JSON; nulls → empty).
/// Defensive against LLMs that emit richer-than-asked-for structures.
/// </summary>
public sealed class StringOrObjectListConverter : JsonConverter<IReadOnlyCollection<string>>
{
    public override bool HandleNull => true;

    public override IReadOnlyCollection<string> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return Array.Empty<string>();

        if (reader.TokenType == JsonTokenType.String)
            return new[] { reader.GetString() ?? string.Empty };

        if (reader.TokenType != JsonTokenType.StartArray)
            throw new JsonException($"Expected array, got {reader.TokenType}.");

        var list = new List<string>();
        while (reader.Read())
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.EndArray:
                    return list;
                case JsonTokenType.String:
                    list.Add(reader.GetString() ?? string.Empty);
                    break;
                case JsonTokenType.Null:
                    list.Add(string.Empty);
                    break;
                case JsonTokenType.Number:
                    list.Add(reader.GetDouble().ToString(System.Globalization.CultureInfo.InvariantCulture));
                    break;
                case JsonTokenType.True:
                    list.Add("true");
                    break;
                case JsonTokenType.False:
                    list.Add("false");
                    break;
                case JsonTokenType.StartObject:
                case JsonTokenType.StartArray:
                    using (var doc = JsonDocument.ParseValue(ref reader))
                        list.Add(StringifyElement(doc.RootElement));
                    break;
                default:
                    throw new JsonException($"Unexpected token {reader.TokenType} in string list.");
            }
        }
        return list;
    }

    public override void Write(Utf8JsonWriter writer, IReadOnlyCollection<string> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var s in value) writer.WriteStringValue(s);
        writer.WriteEndArray();
    }

    private static string StringifyElement(JsonElement element)
    {
        // Prefer human-friendly forms for common LLM ticket shapes.
        if (element.ValueKind == JsonValueKind.Object)
        {
            string? Pick(params string[] keys)
            {
                foreach (var k in keys)
                    if (element.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String)
                        return v.GetString();
                return null;
            }
            var title = Pick("title", "name", "summary", "id");
            var description = Pick("description", "details", "acceptanceCriteria", "body");
            if (title is not null && description is not null) return $"{title} — {description}";
            if (title is not null) return title;
            if (description is not null) return description;
        }
        return element.GetRawText();
    }
}
