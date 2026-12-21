using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance
{

    /// <summary>
    /// An outside content safety service, such as <c>GuardrailContentSafetyCloudAdapter</c>.
    /// </summary>
    /// <seealso cref="GuardrailContentSafetyCloudAdapter"/>
    /// <seealso cref="GuardrailOptions"/>
    public interface IGuardrailContentSafetyFilter
    {
        /// <summary>
        /// Checks a text for unsafe content.
        /// </summary>
        /// <param name="text">
        /// The text.
        /// </param>
        /// <param name="stage">
        /// The stage of the call.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// The findings.
        /// </returns>
        /// <seealso cref="IGuardrailContentSafetyFilter"/>
        Task<IReadOnlyList<GuardrailFinding>> EvaluateAsync(string text, string stage = "input", CancellationToken ct = default);

        /// <summary>
        /// Gets whether the filter can look at content.
        /// </summary>
        /// <seealso cref="IGuardrailContentSafetyFilter"/>
        /// <seealso cref="GuardrailEvaluationState"/>
        GuardrailEvaluationState EvaluationState { get; }
    }
}
