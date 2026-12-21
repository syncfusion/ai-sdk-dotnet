using System.Text.Json;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Governance;

internal static class GuardrailOutputChecks
{
    internal static bool MatchesSchema(string output, string schemaJson)
    {
        JsonNode? parsed;
        try { parsed = JsonNode.Parse(output); }
        catch (JsonException) { return false; }
        var schema = JsonNode.Parse(schemaJson)?.AsObject();
        if (schema is null || parsed is not JsonObject value) return false;
        if (schema["required"] is JsonArray required && required.Any(key => value[key!.GetValue<string>()] is null)) return false;
        if (schema["properties"] is JsonObject properties)
        {
            foreach (var (key, definition) in properties)
            {
                var expected = definition?["type"]?.GetValue<string>();
                if (value[key] is { } actual && expected is not null && TypeName(actual) != expected) return false;
            }
        }
        return true;
    }

    private static string TypeName(JsonNode node) => node switch
    {
        JsonArray => "array",
        JsonObject => "object",
        JsonValue v when v.TryGetValue<bool>(out _) => "boolean",
        JsonValue v when v.TryGetValue<int>(out _) => "integer",
        JsonValue v when v.TryGetValue<double>(out _) => "number",
        _ => "string",
    };

    internal static bool ValidateA2UiPalette(string output, ISet<string> allowedComponents, out string? unapprovedComponent)
    {
        unapprovedComponent = null;
        JsonNode? parsed;
        try { parsed = JsonNode.Parse(output); }
        catch (JsonException) { return true; }
        return WalkPalette(parsed, allowedComponents, out unapprovedComponent);
    }

    private static bool WalkPalette(JsonNode? node, ISet<string> allowed, out string? unapproved)
    {
        unapproved = null;
        switch (node)
        {
            case JsonObject obj:
                if (obj["componentType"] is JsonValue ct && ct.TryGetValue<string>(out var name) && !allowed.Contains(name))
                {
                    unapproved = name;
                    return false;
                }
                foreach (var (_, child) in obj)
                {
                    if (!WalkPalette(child, allowed, out unapproved))
                        return false;
                }
                return true;
            case JsonArray arr:
                foreach (var item in arr)
                {
                    if (!WalkPalette(item, allowed, out unapproved))
                        return false;
                }
                return true;
            default:
                return true;
        }
    }
}
