using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
}

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// What a guardrail did after checking content.
    /// </summary>
    /// <seealso cref="GuardrailFinding"/>
    public enum GuardrailActionKind
    {
        /// <summary>
        /// Let the content through.
        /// </summary>
        /// <seealso cref="GuardrailActionKind"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("Allow")] Allow,
        /// <summary>
        /// Replaced sensitive values with tokens.
        /// </summary>
        /// <seealso cref="GuardrailActionKind"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("Mask")] Mask,
        /// <summary>
        /// Removed or neutralized unsafe content.
        /// </summary>
        /// <seealso cref="GuardrailActionKind"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("Sanitize")] Sanitize,
        /// <summary>
        /// Required approval for tool calls.
        /// </summary>
        /// <seealso cref="GuardrailActionKind"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("RequireApprovalOnTools")] RequireApprovalOnTools,
        /// <summary>
        /// Stopped the run.
        /// </summary>
        /// <seealso cref="GuardrailActionKind"/>
        /// <seealso cref="GuardrailFinding"/>
        [JsonStringEnumMemberName("BlockRun")] BlockRun,
    }
}
