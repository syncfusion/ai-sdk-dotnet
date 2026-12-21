using System.Text.Json;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Providers;

/// <summary>
/// Rewrites tool schemas so that Gemini accepts them, and keeps Gemini's thought signatures.
/// </summary>
/// <remarks>
/// Gemini rejects some JSON Schema keywords. The sanitizer removes <c>$schema</c>, <c>$id</c>,
/// <c>$ref</c>, <c>$defs</c>,
/// <c>definitions</c>, <c>additionalProperties</c>, <c>default</c>, <c>examples</c>, <c>const</c>
/// and <c>title</c>, turns a type list
/// such as <c>["string","null"]</c> into <c>nullable</c>, and replaces <c>const</c> with a
/// one-value <c>enum</c>.
/// </remarks>
internal static class ProviderGeminiSchemaSanitizer
{
    private static readonly HashSet<string> StrippedKeywords = new(StringComparer.Ordinal)
    {
        "$schema", "additionalProperties", "default", "examples",
        "$id", "$ref", "$defs", "definitions", "const", "title",
    };

    /// <summary>
    /// Makes a tool schema acceptable to Gemini.
    /// </summary>
    /// <param name="schemaJson">
    /// The schema as JSON text.
    /// </param>
    /// <returns>
    /// The cleaned schema. An empty schema returns <c>{"type":"object"}</c>.
    /// </returns>
    public static string Sanitize(string schemaJson)
    {
        if (string.IsNullOrWhiteSpace(schemaJson))
            return """{"type":"object"}""";
        var node = JsonNode.Parse(schemaJson);
        var sanitized = SanitizeNode(node);
        return sanitized?.ToJsonString() ?? """{"type":"object"}""";
    }

    /// <summary>
    /// Makes a tool schema acceptable to Gemini.
    /// </summary>
    /// <param name="schemaElement">
    /// The schema.
    /// </param>
    /// <returns>
    /// The cleaned schema.
    /// </returns>
    public static JsonElement SanitizeElement(JsonElement schemaElement)
    {
        var json = Sanitize(schemaElement.GetRawText());
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    /// <summary>
    /// Adds a thought signature to a Gemini function-call part, so that it can be sent back with
    /// the next request.
    /// </summary>
    /// <param name="functionCallPart">
    /// The function-call part.
    /// </param>
    /// <param name="thoughtSignature">
    /// The signature, or <c>null</c> to leave the part unchanged.
    /// </param>
    /// <returns>
    /// The part with the signature added.
    /// </returns>
    public static JsonElement PreserveThoughtSignature(JsonElement functionCallPart, string? thoughtSignature)
    {
        var node = JsonNode.Parse(functionCallPart.GetRawText()) as JsonObject ?? new JsonObject();
        if (!string.IsNullOrEmpty(thoughtSignature))
            node["thoughtSignature"] = thoughtSignature;
        using var doc = JsonDocument.Parse(node.ToJsonString());
        return doc.RootElement.Clone();
    }

    /// <summary>
    /// Reads the thought signature from a Gemini part.
    /// </summary>
    /// <param name="part">
    /// The part.
    /// </param>
    /// <returns>
    /// The signature, or <c>null</c> if there is none.
    /// </returns>
    public static string? ExtractThoughtSignature(JsonElement part) =>
        part.ValueKind == JsonValueKind.Object && part.TryGetProperty("thoughtSignature", out var ts) && ts.ValueKind == JsonValueKind.String
            ? ts.GetString()
            : null;

    private static JsonNode? SanitizeNode(JsonNode? node)
    {
        if (node is JsonArray arr)
        {
            var nextArr = new JsonArray();
            foreach (var item in arr)
                nextArr.Add(SanitizeNode(item?.DeepClone()));
            return nextArr;
        }

        if (node is not JsonObject obj)
            return node?.DeepClone();

        var outObj = new JsonObject();
        var hasConst = obj.TryGetPropertyValue("const", out var constVal) && constVal is not null;

        foreach (var (key, value) in obj)
        {
            if (StrippedKeywords.Contains(key))
                continue;

            if (TryRewriteKeyword(outObj, key, value))
                continue;

            outObj[key] = SanitizeNode(value);
        }

        if (hasConst && !outObj.ContainsKey("enum"))
        {
            outObj["enum"] = new JsonArray(constVal!.DeepClone());
        }

        if (outObj.TryGetPropertyValue("properties", out var pNode) && pNode is JsonObject pObj && pObj.Count == 0)
        {
            outObj.Remove("required");
        }

        return outObj;
    }

    private static bool TryRewriteKeyword(JsonObject outObj, string key, JsonNode? value)
    {
        if (key == "type" && value is JsonArray typeArr)
        {
            var types = typeArr
                .Select(t => t?.GetValue<string>())
                .Where(t => !string.IsNullOrEmpty(t))
                .ToList();
            var hasNull = types.Remove("null");
            var primary = types.FirstOrDefault() ?? "string";
            outObj["type"] = primary;
            if (hasNull)
                outObj["nullable"] = true;
            return true;
        }

        if (key == "required" && value is JsonArray reqArr && reqArr.Count == 0)
            return true;

        if (key == "properties" && value is JsonObject propsObj)
        {
            var cleanProps = new JsonObject();
            foreach (var (propName, propSchema) in propsObj)
                cleanProps[propName] = SanitizeNode(propSchema);
            outObj["properties"] = cleanProps;
            if (cleanProps.Count == 0)
                outObj.Remove("required");
            return true;
        }

        return false;
    }
}
