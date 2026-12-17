namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// One timed step in a run, such as a model call or a tool call.
    /// </summary>
    /// <remarks>
    /// Spans form the run's trace. Only the fields that apply to the span's
    /// <see cref="RunSpanKind"/> are set.
    /// </remarks>
    /// <param name="Kind">
    /// The type of step.
    /// </param>
    /// <param name="StartOrdinal">
    /// Start time in milliseconds from the start of the run.
    /// </param>
    /// <param name="State">
    /// The outcome.
    /// </param>
    /// <param name="ToolName">
    /// Tool name for tool spans. Defaults to <c>null</c>.
    /// </param>
    /// <param name="SourceRunId">
    /// Run identifier for delegated sub-agent spans. Defaults to <c>null</c>.
    /// </param>
    /// <param name="TokenCounts">
    /// Token usage for model spans. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Provider">
    /// Provider name for model spans. Defaults to <c>null</c>.
    /// </param>
    /// <param name="SessionId">
    /// Sandbox session identifier for sandbox spans. Defaults to <c>null</c>.
    /// </param>
    /// <param name="DurationMs">
    /// Duration in milliseconds, or <c>null</c> if still open. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ExitCode">
    /// Exit code for sandbox spans. Defaults to <c>null</c>.
    /// </param>
    /// <param name="IncludedTokens">
    /// Tokens kept in context for context spans. Defaults to <c>null</c>.
    /// </param>
    /// <param name="TrimmedTokens">
    /// Tokens removed from context for context spans. Defaults to <c>null</c>.
    /// </param>
    /// <param name="MaskedCount">
    /// Number of values masked for context spans. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Attributes">
    /// Extra string attributes, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ModelId">
    /// Model identifier for model spans. Defaults to <c>null</c>.
    /// </param>
    /// <param name="StartMs">
    /// Milliseconds from the run start to when the operation began, or <c>null</c> when the runner
    /// has no span timing. Defaults to <c>null</c>.
    /// </param>
    /// <param name="FinishReason">
    /// Model spans only: why the model call stopped, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="RawFinishReason">
    /// Model spans only: the provider's own finish reason, at most 64 characters, or <c>null</c>.
    /// Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="RunSpanKind"/>
    /// <seealso cref="RunRecord"/>
    public sealed record RunSpan(
        RunSpanKind Kind,
[property: System.Text.Json.Serialization.JsonPropertyName("startOffset")] double StartOrdinal,
        RunSpanState State,
        string? ToolName = null,
        string? SourceRunId = null,
        ModelTokenCounts? TokenCounts = null,
        string? Provider = null,
        string? SessionId = null,
        double? DurationMs = null,
        int? ExitCode = null,
        int? IncludedTokens = null,
        int? TrimmedTokens = null,
        int? MaskedCount = null,
        IReadOnlyDictionary<string, string>? Attributes = null,
        string? ModelId = null,
        double? StartMs = null,
        FinishReason? FinishReason = null,
        string? RawFinishReason = null);
}
