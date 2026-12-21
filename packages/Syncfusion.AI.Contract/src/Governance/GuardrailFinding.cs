namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A problem a guardrail found in content.
    /// </summary>
    /// <param name="RuleId">
    /// The rule that fired.
    /// </param>
    /// <param name="Category">
    /// Category of the problem.
    /// </param>
    /// <param name="Severity">
    /// How serious the problem is.
    /// </param>
    /// <param name="ActionTaken">
    /// What the guardrail did.
    /// </param>
    /// <param name="Description">
    /// Explanation of the finding.
    /// </param>
    /// <seealso cref="GuardrailInspectionResult"/>
    public sealed record GuardrailFinding(string RuleId, GuardrailCategoryKind Category, GuardrailSeverity Severity, GuardrailActionKind ActionTaken, string Description);
}
