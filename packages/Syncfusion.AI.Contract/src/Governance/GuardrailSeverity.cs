using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// How serious a guardrail finding is.
    /// </summary>
    /// <seealso cref="GuardrailFinding"/>
    public enum GuardrailSeverity
    {
        /// <summary>
        /// Minor.
        /// </summary>
        /// <seealso cref="GuardrailSeverity"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("Low")] Low,
        /// <summary>
        /// Moderate.
        /// </summary>
        /// <seealso cref="GuardrailSeverity"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("Medium")] Medium,
        /// <summary>
        /// Serious.
        /// </summary>
        /// <seealso cref="GuardrailSeverity"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("High")] High,
        /// <summary>
        /// Must be handled at once.
        /// </summary>
        /// <seealso cref="GuardrailSeverity"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("Critical")] Critical,
    }
}
