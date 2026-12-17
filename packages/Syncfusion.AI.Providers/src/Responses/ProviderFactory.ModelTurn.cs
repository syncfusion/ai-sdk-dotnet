using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    /// <summary>
    /// The kinds whose tool calls have no id on the wire get these ids, as each kind's whole-answer
    /// parser gives them.
    /// </summary>
    private static string ToolIdPrefix(string kind) => kind switch
    {
        "anthropic" => "toolu_",
        "gemini" => "gemini-call-",
        "bedrock" => "tooluse-",
        _ => "call-",
    };

    /// <summary>
    /// Turns a streamed answer into the turn the whole-answer parser gives for the same answer.
    /// </summary>
    internal static ModelTurn ToModelTurn(string kind, bool openAiFamily, StreamedTurn streamed)
    {
        var prefix = ToolIdPrefix(kind);
        var calls = streamed.ToolCalls.Count > 0
            ? streamed.ToolCalls.Select((c, i) => new ToolCall(string.IsNullOrEmpty(c.Id) ? $"{prefix}{i + 1}" : c.Id, c.Name, c.ArgumentsJson)).ToList()
            : null;
        var reasoning = streamed.Reasoning.Length > 0 ? streamed.Reasoning : null;
        var (finish, rawFinish) = FinishFields(streamed.FinishReason, calls is not null);
        if (kind is "anthropic" or "gemini" or "bedrock")
            return new ModelTurn(calls, streamed.Text, streamed.TokenCounts, reasoning, FinishReason: finish, RawFinishReason: rawFinish);
        var refusal = streamed.Refusal;
        var filtered = finish == FinishReason.ContentFilter || !string.IsNullOrEmpty(refusal);
        return new ModelTurn(
            calls,
            streamed.Text.Length > 0 ? streamed.Text : refusal ?? "",
            streamed.TokenCounts,
            reasoning,
            FailureReason: filtered ? RunFailureKind.PolicyBlocked : null,
            SystemFingerprint: streamed.SystemFingerprint,
            ResolvedModel: streamed.Model,
            FinishReason: finish,
            RawFinishReason: rawFinish);
    }

    /// <summary>
    /// The finish-reason fields of a turn: the normalized value and the native one (RG-08 D3, D4).
    /// Both are <c>null</c> when the provider sent none.
    /// </summary>
    internal static (FinishReason? Finish, string? Raw) FinishFields(string? raw, bool hasToolCalls = false)
    {
        if (string.IsNullOrWhiteSpace(raw)) return (null, null);
        var (normalized, _) = ProviderWireNormalizer.NormalizeFinishReason(raw);
        // Gemini answers STOP when it calls a function.
        if (hasToolCalls && normalized == "stop" && string.Equals(raw.Trim(), "STOP", StringComparison.OrdinalIgnoreCase)) normalized = "tool_calls";
        var trimmed = raw.Trim();
        return (FinishReasons.Parse(normalized), trimmed.Length > 64 ? trimmed[..64] : trimmed);
    }

    /// <summary>
    /// Builds token counts: <c>Input</c> and <c>Output</c> are totals, and a breakdown field stays
    /// <c>null</c> when the provider did not report it (RG-08 D1).
    /// </summary>
    private static int? IntOf(JsonElement parent, string name) =>
        parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.Number ? el.GetInt32() : null;
}
