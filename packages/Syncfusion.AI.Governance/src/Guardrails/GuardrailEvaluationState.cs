namespace Syncfusion.AI.Governance
{

    /// <summary>
    /// Whether a safety stage looked at the content: <c>evaluated</c>, <c>not_evaluated</c> with a
    /// reason, or <c>failed</c>.
    /// </summary>
    /// <param name="Status">
    /// <c>evaluated</c>, <c>not_evaluated</c> or <c>failed</c>.
    /// </param>
    /// <param name="Reason">
    /// For <c>not_evaluated</c>, one of <see cref="GuardrailNotEvaluatedCodes"/>.
    /// </param>
    /// <seealso cref="GuardrailOnnxNerClassifier"/>
    /// <seealso cref="GuardrailContentSafetyCloudAdapter"/>
    /// <seealso cref="IGuardrailContentSafetyFilter"/>
    public sealed record GuardrailEvaluationState(string Status, string? Reason = null)
    {
        /// <summary>
        /// The stage looked at the content.
        /// </summary>
        /// <seealso cref="GuardrailEvaluationState"/>
        public static GuardrailEvaluationState Evaluated { get; } = new("evaluated");

        /// <summary>
        /// The stage failed.
        /// </summary>
        /// <seealso cref="GuardrailEvaluationState"/>
        public static GuardrailEvaluationState Failed { get; } = new("failed");

        /// <summary>
        /// The stage did not look at the content.
        /// </summary>
        /// <param name="reason">
        /// One of <see cref="GuardrailNotEvaluatedCodes"/>.
        /// </param>
        /// <returns>
        /// The state.
        /// </returns>
        /// <seealso cref="GuardrailEvaluationState"/>
        public static GuardrailEvaluationState CreateNotEvaluated(string reason) => new("not_evaluated", reason);
    }
}
