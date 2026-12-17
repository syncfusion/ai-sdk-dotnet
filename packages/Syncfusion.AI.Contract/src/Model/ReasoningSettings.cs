namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Reasoning settings for a model call.
    /// </summary>
    /// <param name="Effort">
    /// How much the model reasons, or <c>null</c> to send nothing. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Summary">
    /// Whether to return a summary, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="ReasoningEffort"/>
    /// <seealso cref="ReasoningSummary"/>
    /// <seealso cref="ModelCallSettings"/>
    public sealed record ReasoningSettings(ReasoningEffort? Effort = null, ReasoningSummary? Summary = null);
}
