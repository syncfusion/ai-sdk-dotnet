namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Token usage for one model call.
    /// </summary>
    /// <param name="Input">
    /// Tokens in the prompt.
    /// </param>
    /// <param name="Output">
    /// Tokens in the response, reasoning tokens included.
    /// </param>
    /// <param name="CachedInput">
    /// The part of <paramref name="Input"/> read from the provider's cache, or <c>null</c> when the
    /// provider does not report it. Defaults to <c>null</c>.
    /// </param>
    /// <param name="CacheWriteInput">
    /// The part of <paramref name="Input"/> written to the provider's cache, or <c>null</c>.
    /// Defaults to <c>null</c>.
    /// </param>
    /// <param name="ReasoningOutput">
    /// The part of <paramref name="Output"/> spent on reasoning, or <c>null</c>. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <seealso cref="ModelTurn"/>
    /// <seealso cref="RunSpan"/>
    /// <seealso cref="StepFinishedPayload"/>
    public sealed record ModelTokenCounts(int Input, int Output, int? CachedInput = null, int? CacheWriteInput = null, int? ReasoningOutput = null);
}
