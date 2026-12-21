using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Checks tool input examples, tool context and tool or output schemas before a run starts.
/// </summary>
internal static class ToolSchemaChecks
{
    /// <summary>
    /// Every <c>InputExamples</c> input must match the tool's input schema, or the tool is refused
    /// with <c>tool.schema_invalid</c>.
    /// </summary>
    internal static void AssertInputExamples(ToolDeclaration declaration, JsonElement schema)
    {
        if (declaration.InputExamples is not { Count: > 0 } examples) return;
        for (var index = 0; index < examples.Count; index++)
        {
            var violations = ToolInputSchema.Validate(schema, examples[index]);
            if (violations.Count > 0)
                throw new AIException($"Tool '{declaration.Name}' inputExamples[{index}] does not match its inputSchema: {string.Join("; ", violations)}", AIErrorCodes.ToolSchemaInvalid);
        }
    }

    private static readonly JsonElement NullJson = JsonDocument.Parse("null").RootElement.Clone();

    /// <summary>
    /// R10.3: checks each tool's <c>ToolsContext</c> entry against its context schema before the
    /// run has a record.
    /// </summary>
    internal static void AssertToolsContext(IReadOnlyDictionary<string, (ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler)> tools, IReadOnlyDictionary<string, JsonElement>? toolsContext)
    {
        foreach (var (name, tool) in tools)
        {
            if (tool.Declaration.ContextSchemaJson is not { } schemaJson) continue;
            using var schema = ParseSchemaDocument(schemaJson);
            var entry = toolsContext is not null && toolsContext.TryGetValue(name, out var found) ? found : NullJson;
            var violations = ToolInputSchema.Validate(schema.RootElement, entry);
            if (violations.Count > 0)
                throw new AIException($"The toolsContext of tool '{name}' is invalid: {violations[0]}", AIErrorCodes.RunnerContextInvalid);
        }
    }

    internal static JsonDocument ParseSchemaDocument(string? schemaJson) =>
        JsonDocument.Parse(string.IsNullOrWhiteSpace(schemaJson) ? "{}" : schemaJson);

    internal static void AssertToolSchema(string subject, JsonElement schema, ToolSchemaKeywordMode mode)
    {
        // Item 32: the root of a structured output schema must be an object.
        if (subject == "Output schema" && schema.ValueKind == JsonValueKind.Object
            && schema.TryGetProperty("type", out var rootType)
            && !(rootType.ValueKind == JsonValueKind.String && rootType.GetString() == "object"))
            throw new AIException($"Output schema must have an object root, not '{rootType}'.", AIErrorCodes.StructuredInvalidSchema);
        var all = ToolInputSchema.UnsupportedKeywords(schema);
        // Warn covers unsupported keywords only; a rejected pattern always throws.
        var issues = mode == ToolSchemaKeywordMode.Warn ? all.Where(issue => issue.Keyword == "pattern").ToList() : all;
        if (issues.Count == 0) return;
        var first = issues[0];
        var what = first.Keyword == "pattern" ? "a rejected pattern" : "unsupported schema keyword";
        throw new AIException(
            $"{subject} uses {what} '{first.Keyword}' at '{(first.Pointer.Length == 0 ? "/" : first.Pointer)}'.",
            AIErrorCodes.ToolSchemaUnsupportedKeyword);
    }
}
