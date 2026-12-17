namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A safety stage that did not evaluate, as the pipeline reports it to the runner.
    /// </summary>
    /// <param name="Stage">
    /// The stage, such as <c>cloud-content-safety</c> or <c>ner</c>.
    /// </param>
    /// <param name="Reason">
    /// One of the <c>GuardrailNotEvaluatedCodes</c> constants in <c>Syncfusion.AI.Governance</c>.
    /// </param>
    /// <seealso cref="GuardrailInspectionResult"/>
    public sealed record GuardrailNotEvaluatedStage(string Stage, string Reason);
}
