using System.Text.Json;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Contract;

/// <summary>
/// Strict structured output (OpenAI <c>strict: true</c>): the schema form providers need, and the
/// removal of the <c>null</c> values that form adds.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using System.Text.Json.Nodes;
///
/// var schema = JsonNode.Parse("""
/// {"type":"object","properties":{"city":{"type":"string"}}}
/// """)!;
///
/// var strict = StrictOutputSchema.ToStrict(schema);
/// Console.WriteLine(strict["additionalProperties"]); // false
/// </code>
/// </example>
/// <seealso cref="NeedsApprovalContext"/>
public static class StrictOutputSchema
{
    /// <summary>
    /// Turns a schema into the strict form, on a copy: every object node gets
    /// <c>additionalProperties: false</c>, lists every property in
    /// <c>required</c>, and a property that was optional becomes nullable.
    /// </summary>
    /// <param name="schema">
    /// The JSON Schema to convert. It is not changed.
    /// </param>
    /// <seealso cref="StrictOutputSchema"/>
    public static JsonNode ToStrict(JsonNode schema)
    {
        if (schema is not JsonObject source) return schema.DeepClone();
        var result = (JsonObject)source.DeepClone();
        if (source["properties"] is JsonObject properties)
        {
            StrictenProperties(source, properties, result);
        }
        else if (source["type"] is JsonValue t && t.TryGetValue<string>(out var type) && type == "object")
        {
            result["additionalProperties"] = false;
        }
        if (source["items"] is JsonObject items) result["items"] = ToStrict(items);
        if (source["anyOf"] is JsonArray any) result["anyOf"] = new JsonArray(any.Select(b => b is JsonObject ? ToStrict(b) : b?.DeepClone()).ToArray());
        return result;
    }

    private static void StrictenProperties(JsonObject source, JsonObject properties, JsonObject result)
    {
        var required = new HashSet<string>(source["required"] is JsonArray r ? r.Select(x => x?.GetValue<string>() ?? "") : [], StringComparer.Ordinal);
        var strictProperties = new JsonObject();
        foreach (var (key, value) in properties)
        {
            if (value is not JsonObject child) { strictProperties[key] = value?.DeepClone(); continue; }
            var strict = (JsonObject)ToStrict(child);
            strictProperties[key] = required.Contains(key) ? strict : WithNull(strict);
        }
        result["properties"] = strictProperties;
        result["required"] = new JsonArray(strictProperties.Select(p => (JsonNode)JsonValue.Create(p.Key)!).ToArray());
        result["additionalProperties"] = false;
    }

    private static JsonObject WithNull(JsonObject node)
    {
        if (node["enum"] is JsonArray values)
        {
            if (values.Any(v => v is null)) return node;
            var copy = (JsonObject)node.DeepClone();
            ((JsonArray)copy["enum"]!).Add(null);
            return copy;
        }
        if (node["anyOf"] is JsonArray any)
        {
            if (any.Any(b => b is JsonObject o && o["type"]?.GetValue<string>() == "null")) return node;
            var copy = (JsonObject)node.DeepClone();
            ((JsonArray)copy["anyOf"]!).Add(new JsonObject { ["type"] = "null" });
            return copy;
        }
        if (node["type"] is null) return new JsonObject { ["anyOf"] = new JsonArray(node.DeepClone(), new JsonObject { ["type"] = "null" }) };
        var types = node["type"] is JsonArray arr ? arr.Select(x => x!.GetValue<string>()).ToList() : [node["type"]!.GetValue<string>()];
        if (types.Contains("null")) return node;
        var result = (JsonObject)node.DeepClone();
        result["type"] = new JsonArray(types.Append("null").Select(x => (JsonNode)JsonValue.Create(x)!).ToArray());
        return result;
    }

    /// <summary>
    /// Removes the <c>null</c> values strict mode added: a <c>null</c> property the caller's schema
    /// does not list in <c>required</c> and does not allow to be <c>null</c>.
    /// </summary>
    /// <param name="schema">
    /// The caller's original schema, before conversion to the strict form.
    /// </param>
    /// <param name="value">
    /// The model's answer, parsed as JSON.
    /// </param>
    /// <seealso cref="StrictOutputSchema"/>
    public static JsonElement StripAddedNulls(JsonElement schema, JsonElement value)
    {
        var node = JsonNode.Parse(value.GetRawText());
        return JsonSerializer.SerializeToElement(Strip(schema, node));
    }

    private static JsonNode? Strip(JsonElement schema, JsonNode? value)
    {
        if (schema.ValueKind != JsonValueKind.Object) return value;
        if (value is JsonArray array)
        {
            if (!schema.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Object) return value;
            return new JsonArray(array.Select(item => Strip(items, item?.DeepClone())).ToArray());
        }
        if (value is not JsonObject obj) return value;
        return StripObject(schema, obj);
    }

    private static JsonObject StripObject(JsonElement schema, JsonObject obj)
    {
        var required = schema.TryGetProperty("required", out var req) && req.ValueKind == JsonValueKind.Array
            ? req.EnumerateArray().Select(x => x.GetString()).ToHashSet()
            : [];
        var hasProperties = schema.TryGetProperty("properties", out var properties) && properties.ValueKind == JsonValueKind.Object;
        var result = new JsonObject();
        foreach (var (key, child) in obj)
        {
            JsonElement property = default;
            var known = hasProperties && properties.TryGetProperty(key, out property);
            if (child is null && known && !required.Contains(key) && !AllowsNull(property)) continue;
            result[key] = known ? Strip(property, child?.DeepClone()) : child?.DeepClone();
        }
        return result;
    }

    private static bool AllowsNull(JsonElement property)
    {
        if (property.ValueKind != JsonValueKind.Object || !property.TryGetProperty("type", out var type)) return false;
        return type.ValueKind == JsonValueKind.String
            ? type.GetString() == "null"
            : type.ValueKind == JsonValueKind.Array && type.EnumerateArray().Any(x => x.GetString() == "null");
    }
}
