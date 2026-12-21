namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The outcome of a guardrail check.
    /// </summary>
    /// <param name="IsAllowed">
    /// <c>false</c> when the content must not be used.
    /// </param>
    /// <param name="ProcessedContent">
    /// The content after masking or sanitizing.
    /// </param>
    /// <param name="ShouldRequireToolApproval">
    /// <c>true</c> when tool calls in this run must be approved.
    /// </param>
    /// <param name="RequiresLocalModel">
    /// <c>true</c> when the run must use a local model.
    /// </param>
    /// <param name="Findings">
    /// Problems found.
    /// </param>
    /// <param name="NotEvaluatedStages">
    /// The safety stages that did not look at this content, or <c>null</c> when every configured
    /// stage did. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ShouldFailOnNotEvaluated">
    /// <c>true</c> when the pipeline asks the run to fail because a stage did not evaluate.
    /// Defaults to <c>false</c>.
    /// </param>
    /// <seealso cref="IGuardrailPipeline"/>
    public sealed record GuardrailInspectionResult(
        bool IsAllowed,
        string ProcessedContent,
        bool ShouldRequireToolApproval,
        bool RequiresLocalModel,
        IReadOnlyList<GuardrailFinding> Findings,
        IReadOnlyList<GuardrailNotEvaluatedStage>? NotEvaluatedStages = null,
        bool ShouldFailOnNotEvaluated = false);
}
