using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Tests whether a model answer is JSON and whether it matches an output schema.
/// </summary>
internal static class AnswerSchemaCheck
{
    internal static bool IsJsonText(string output)
    {
        try { using var _ = JsonDocument.Parse(output); return true; }
        catch (JsonException) { return false; }
    }

    internal static bool MatchesSchema(string output, string schemaJson, JsonElement? cachedSchema, bool strict = false)
    {
        JsonDocument parsed;
        try { parsed = JsonDocument.Parse(output); }
        catch (JsonException) { return false; }
        using (parsed)
        {
            if (parsed.RootElement.ValueKind != JsonValueKind.Object) return false;
            using var schemaDoc = cachedSchema is null ? JsonDocument.Parse(schemaJson) : null;
            var schemaRoot = cachedSchema ?? schemaDoc!.RootElement;
            var answer = strict ? StrictOutputSchema.StripAddedNulls(schemaRoot, parsed.RootElement) : parsed.RootElement;
            return ToolInputSchema.Validate(schemaRoot, answer).Count == 0;
        }
    }
}
