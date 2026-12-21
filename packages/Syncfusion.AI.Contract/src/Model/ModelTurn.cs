using System.Text.Json.Nodes;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// One model response: tool calls, text, token counts and diagnostic details.
    /// </summary>
    /// <remarks>
    /// A model function passed to <c>SfRunner</c> returns a <see cref="ModelTurn"/> for each call.
    /// A turn with <see cref="ToolCalls"/> makes the runner run the tools and call the model again.
    /// </remarks>
    /// <param name="ToolCalls">
    /// Tools the model asks to run, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Text">
    /// The model's text, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="TokenCounts">
    /// Token usage, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Reasoning">
    /// The model's reasoning text, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Citations">
    /// Sources that support the text, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="FailureReason">
    /// Set when the call failed, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="UIDefinitions">
    /// Generated UI definitions, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="SystemFingerprint">
    /// Backend fingerprint reported by the provider, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ResolvedModel">
    /// The exact model name the provider used, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="FinishReason">
    /// Why the model stopped. One of <c>stop</c>, <c>length</c>, <c>tool_calls</c>,
    /// <c>content_filter</c>, <c>error</c> or <c>other</c> (see <see cref="FinishReasons.Parse"/>),
    /// or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ExecutedToolCalls">
    /// Tool calls a framework already ran with its own tools, or <c>null</c>. The runner records
    /// them and never runs them again. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ProviderMetadata">
    /// Provider-only response data keyed by provider kind, or <c>null</c>. It is not written to the
    /// run record. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Warnings">
    /// Codes for settings the provider could not honor, such as <c>reasoning_unsupported</c>, or
    /// <c>null</c>. The runner writes them to the model span as <c>sf.ai.warning</c>. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <param name="RawFinishReason">
    /// The provider's own finish reason, at most 64 characters, or <c>null</c>. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <param name="Response">
    /// What the provider said about its response (id, model, time, headers), or <c>null</c>. It is
    /// not written to the run record. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="RunMessage"/>
    public sealed record ModelTurn(
        IReadOnlyList<ToolCall>? ToolCalls = null,
        string? Text = null,
        ModelTokenCounts? TokenCounts = null,
        string? Reasoning = null,
        IReadOnlyList<CitationSource>? Citations = null,
        RunFailureKind? FailureReason = null,
        IReadOnlyList<UIDefinition>? UIDefinitions = null,
        string? SystemFingerprint = null,
        string? ResolvedModel = null,
        FinishReason? FinishReason = null,
        IReadOnlyList<ToolExecutedCall>? ExecutedToolCalls = null,
        IReadOnlyDictionary<string, JsonObject>? ProviderMetadata = null,
        IReadOnlyList<string>? Warnings = null,
        string? RawFinishReason = null,
        ModelResponseMetadata? Response = null);
}
