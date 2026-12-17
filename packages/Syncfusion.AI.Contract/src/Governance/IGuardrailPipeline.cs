namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Checks prompts, untrusted data and model output for unsafe or sensitive content.
    /// </summary>
    /// <seealso cref="GuardrailInspectionResult"/>
    public interface IGuardrailPipeline
    {
        /// <summary>
        /// Checks a user prompt.
        /// </summary>
        /// <param name="promptText">
        /// The prompt text.
        /// </param>
        /// <param name="identity">
        /// The user who sent it.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// The result, including the processed text.
        /// </returns>
        /// <seealso cref="IGuardrailPipeline"/>
        /// <seealso cref="GuardrailInspectionResult"/>
        /// <seealso cref="TenantIdentityContext"/>
        Task<GuardrailInspectionResult> InspectInputAsync(string promptText, TenantIdentityContext identity, CancellationToken ct = default);
        /// <summary>
        /// Checks content from an outside source, such as a web page or tool output.
        /// </summary>
        /// <param name="sourceIdentifier">
        /// Where the content came from.
        /// </param>
        /// <param name="untrustedContent">
        /// The content to check.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// The result, including the processed text.
        /// </returns>
        /// <seealso cref="IGuardrailPipeline"/>
        /// <seealso cref="GuardrailInspectionResult"/>
        Task<GuardrailInspectionResult> InspectUntrustedDataAsync(string sourceIdentifier, string untrustedContent, CancellationToken ct = default);
        /// <summary>
        /// Checks a model answer.
        /// </summary>
        /// <param name="assistantOutput">
        /// The model's output.
        /// </param>
        /// <param name="expectedJsonSchema">
        /// A JSON Schema the output must match, or <c>null</c>. Defaults to <c>null</c>.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// The result, including the processed text.
        /// </returns>
        /// <seealso cref="IGuardrailPipeline"/>
        /// <seealso cref="GuardrailInspectionResult"/>
        Task<GuardrailInspectionResult> InspectOutputAsync(string assistantOutput, string? expectedJsonSchema = null, CancellationToken ct = default);
        /// <summary>
        /// Removes sensitive values from a run before it is stored.
        /// </summary>
        /// <param name="run">
        /// The run to redact.
        /// </param>
        /// <returns>
        /// A redacted copy of the run.
        /// </returns>
        /// <seealso cref="IGuardrailPipeline"/>
        /// <seealso cref="RunRecord"/>
        RunRecord RedactRunForTraceStore(RunRecord run);
        /// <summary>
        /// Creates a pipeline for one run.
        /// </summary>
        /// <param name="identity">
        /// The user the run belongs to, or <c>null</c>. Defaults to <c>null</c>.
        /// </param>
        /// <returns>
        /// A pipeline scoped to the run. The default implementation returns this pipeline.
        /// </returns>
        /// <seealso cref="IGuardrailPipeline"/>
        /// <seealso cref="TenantIdentityContext"/>
        IGuardrailPipeline CreateRunScope(TenantIdentityContext? identity = null) => this;
    }
}
