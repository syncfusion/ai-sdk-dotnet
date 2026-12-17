using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

internal static class StructuredStream
{
    /// <summary>
    /// True when the text starts a JSON object that has not closed, so the answer was cut off
    /// rather than wrong.
    /// </summary>
    internal static bool IsTruncated(string? text)
    {
        var snapshot = TolerantParser.Read(text ?? "");
        return snapshot is not null && !snapshot.CompletePaths.Contains("");
    }

    /// <summary>
    /// The names of the properties of an object schema whose value is an array: their finished
    /// items are emitted as element updates.
    /// </summary>
    internal static List<string> ArrayProperties(JsonElement schema) =>
        schema.ValueKind == JsonValueKind.Object && schema.TryGetProperty("properties", out var properties) && properties.ValueKind == JsonValueKind.Object
            ? properties.EnumerateObject()
                .Where(p => p.Value.ValueKind == JsonValueKind.Object && p.Value.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String && type.GetString() == "array")
                .Select(p => p.Name).ToList()
            : [];

    /// <summary>
    /// The final update for an attempt's text, checked with the same validator as tool arguments.
    /// </summary>
    internal static StructuredUpdate Final<T>(string text, JsonElement schema)
    {
        JsonDocument parsed;
        try { parsed = JsonDocument.Parse(text); }
        catch (JsonException) { return new StructuredFailedUpdate(["/ is not valid JSON"]); }
        using (parsed)
        {
            if (parsed.RootElement.ValueKind != JsonValueKind.Object) return new StructuredFailedUpdate(["/ must be object"]);
            var violations = ToolInputSchema.Validate(schema, parsed.RootElement);
            if (violations.Count > 0) return new StructuredFailedUpdate(violations);
            return new StructuredCompleteUpdate<T>(JsonSerializer.Deserialize<T>(text, JsonWireFormat.Options)!);
        }
    }
}
