namespace Syncfusion.AI.Governance
{

    /// <summary>
    /// Why a safety stage did not look at the content.
    /// </summary>
    /// <seealso cref="ToolAuthorizationPolicy"/>
    public static class GuardrailNotEvaluatedCodes
    {
        /// <summary>
        /// The adapter is in air-gapped mode and calls nothing outside.
        /// </summary>
        /// <seealso cref="GuardrailNotEvaluatedCodes"/>
        public const string AirGapped = "air_gapped";
        /// <summary>
        /// No evaluator was configured.
        /// </summary>
        /// <seealso cref="GuardrailNotEvaluatedCodes"/>
        public const string NoEvaluator = "no_evaluator";
        /// <summary>
        /// Built-in rules decided, not the engine the label names.
        /// </summary>
        /// <seealso cref="GuardrailNotEvaluatedCodes"/>
        public const string RulesFallback = "rules_fallback";
    }
}
