namespace Syncfusion.AI.Contract;

/// <summary>
/// Tokens used, summed over model calls. A breakdown field is set only when a call reported it.
/// </summary>
/// <param name="InputTokens">
/// All input tokens.
/// </param>
/// <param name="OutputTokens">
/// All output tokens.
/// </param>
/// <param name="TotalTokens">
/// Input plus output.
/// </param>
/// <param name="CachedInputTokens">
/// Input tokens read from the cache, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="CacheWriteInputTokens">
/// Input tokens written to the cache, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="ReasoningTokens">
/// Output tokens spent on reasoning, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <param name="Raw">
/// The provider's usage object as sent. Set on a step only when raw usage is on; never on
/// <c>RunResult.Usage</c>, and never persisted. Defaults to <c>null</c>.
/// </param>
/// <seealso cref="FinishStepEvent"/>
/// <seealso cref="FinishEvent"/>
/// <seealso cref="RunResult"/>
public sealed record RunUsage(int InputTokens, int OutputTokens, int TotalTokens,
    int? CachedInputTokens = null, int? CacheWriteInputTokens = null, int? ReasoningTokens = null, System.Text.Json.Nodes.JsonObject? Raw = null);
