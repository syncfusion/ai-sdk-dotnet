using System.Text.Json;
using System.Text.Json.Nodes;
#if NET9_0_OR_GREATER
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;
#endif

namespace Syncfusion.AI.Contract;

/// <summary>Makes a JSON Schema from a .NET type. Shared by typed tools and typed output.</summary>
internal static class TypeSchemaGenerator
{
    internal static JsonSerializerOptions DefaultOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
#if NET9_0_OR_GREATER
        options.RespectRequiredConstructorParameters = true;
#endif
        return options;
    }

#if NET9_0_OR_GREATER
    /// <summary>The schema of <paramref name="type"/>, or <c>null</c> when it needs <c>$ref</c> or
    /// <c>$defs</c>.</summary>
    internal static string? TryGenerate(Type type, JsonSerializerOptions options)
    {
        // The exporter wants an explicit resolver; a copy keeps the caller's options untouched.
        var exportOptions = options.TypeInfoResolver is null ? new JsonSerializerOptions(options) { TypeInfoResolver = new DefaultJsonTypeInfoResolver() } : options;
        var node = JsonSchemaExporter.GetJsonSchemaAsNode(exportOptions, type);
        return ContainsReference(node) ? null : node.ToJsonString();
    }

    private static bool ContainsReference(JsonNode? node) => node switch
    {
        JsonObject o => o.Any(p => p.Key is "$ref" or "$defs" || ContainsReference(p.Value)),
        JsonArray a => a.Any(ContainsReference),
        _ => false,
    };
#endif
}
