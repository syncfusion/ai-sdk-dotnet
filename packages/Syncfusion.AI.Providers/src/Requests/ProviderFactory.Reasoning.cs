using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private static JsonObject MappedReasoning(string target, ReasoningEffort effort)
    {
        var json = ProviderReasoningMapper.Map(target, effort.ToString().ToLowerInvariant());
        return (JsonObject)JsonNode.Parse(json.GetRawText())!;
    }

    private bool IsReasoningBlocked(string name) => Providers.TryGetValue(name, out var record) && record.Capabilities?.CanReason == false;

    /// <summary>
    /// Step 3 helper (RG-10): applies the run's reasoning settings after the merge and reports the
    /// parts the provider cannot honor.
    /// </summary>
    private static void ApplyReasoning(JsonObject body, string kind, string modelId, bool isBlocked)
    {
        if (ModelCallScopes.CallSettings?.Reasoning is not { } reasoning || (reasoning.Effort is null && reasoning.Summary is null)) return;
        if (isBlocked) { ModelCallScopes.AddWarning("reasoning_unsupported"); return; }
        var effort = reasoning.Effort;
        var wantsSummary = reasoning.Summary is ReasoningSummary.Auto or ReasoningSummary.Detailed;
        switch (kind)
        {
            case "openai" or "azure" or "foundry-local":
                if (effort is { } openAiEffort) CopyReasoning(body, MappedReasoning(kind, openAiEffort));
                if (wantsSummary) ModelCallScopes.AddWarning("reasoning_summary_unsupported");
                break;
            case "anthropic":
                if (effort is { } claudeEffort) CopyReasoning(body, MappedReasoning($"anthropic {modelId}", claudeEffort));
                break;
            case "bedrock":
                ApplyBedrockReasoning(body, modelId, effort, wantsSummary);
                break;
            case "gemini":
                ApplyGeminiReasoning(body, modelId, effort, reasoning.Summary, wantsSummary);
                break;
            case "ollama":
                ApplyOllamaReasoning(body, modelId, effort, wantsSummary);
                break;
        }
    }

    private static void CopyReasoning(JsonObject body, JsonObject mapped)
    {
        foreach (var (key, node) in mapped) body[key] = node?.DeepClone();
    }

    private static void ApplyBedrockReasoning(JsonObject body, string modelId, ReasoningEffort? effort, bool wantsSummary)
    {
        if (!modelId.Contains("anthropic", StringComparison.OrdinalIgnoreCase) && !modelId.Contains("claude", StringComparison.OrdinalIgnoreCase))
        {
            if (effort is not null) ModelCallScopes.AddWarning("reasoning_unsupported");
            if (wantsSummary) ModelCallScopes.AddWarning("reasoning_summary_unsupported");
        }
        else if (effort is { } bedrockEffort) MergeAt(body, ["additionalModelRequestFields"], MappedReasoning($"bedrock {modelId}", bedrockEffort));
    }

    private static void ApplyGeminiReasoning(JsonObject body, string modelId, ReasoningEffort? effort, ReasoningSummary? summary, bool wantsSummary)
    {
        var config = effort is { } geminiEffort ? MappedReasoning($"gemini {modelId}", geminiEffort) : new JsonObject();
        if (summary is not null) config["includeThoughts"] = wantsSummary;
        MergeAt(body, ["generationConfig", "thinkingConfig"], config);
    }

    private static void ApplyOllamaReasoning(JsonObject body, string modelId, ReasoningEffort? effort, bool wantsSummary)
    {
        if (effort is { } ollamaEffort)
        {
            var level = ollamaEffort switch { ReasoningEffort.Minimal or ReasoningEffort.Low => "low", ReasoningEffort.Max or ReasoningEffort.High => "high", _ => "medium" };
            body["think"] = modelId.Contains("gpt-oss", StringComparison.OrdinalIgnoreCase) ? JsonValue.Create(level) : JsonValue.Create(true);
        }
        else if (wantsSummary) body["think"] = true;
    }
}
