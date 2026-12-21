using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    /// <summary>
    /// Step 3 helper (RG-09): applies the run's tool choice after the merge. Unsupported choices go
    /// out as auto with the warning <c>tool_choice_unsupported</c>.
    /// </summary>
    private static void ApplyToolChoice(JsonObject body, string kind, bool hasTools, bool hasToolTurns, string toolsKey)
    {
        if (ModelCallScopes.CallSettings?.ToolChoice is not { } choice || !hasTools) return;
        var mapping = ToolChoiceMapper.Map(kind, choice);
        if (mapping.Unsupported) { ModelCallScopes.AddWarning("tool_choice_unsupported"); return; }
        if (mapping.OmitTools)
        {
            if (!hasToolTurns) body.Remove(toolsKey);
            return;
        }
        if (mapping.Fragment is not { } fragment) return;
        foreach (var (key, value) in fragment)
        {
            if (body[key] is JsonObject existing && value is JsonObject add)
                foreach (var (k, v) in add.ToList()) existing[k] = v?.DeepClone();
            else body[key] = value?.DeepClone();
        }
    }

    /// <summary>
    /// Merges <paramref name="value"/> into the object at <paramref name="path"/>, keeping the
    /// sibling keys that <c>ProviderOptions</c> set.
    /// </summary>
    private static void MergeAt(JsonObject body, string[] path, JsonObject value)
    {
        var target = body;
        foreach (var key in path)
        {
            if (target[key] is not JsonObject child) { child = new JsonObject(); target[key] = child; }
            target = child;
        }
        foreach (var (key, node) in value) target[key] = node?.DeepClone();
    }
}
