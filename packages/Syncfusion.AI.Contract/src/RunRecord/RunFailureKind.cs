using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Why a run or turn failed.
    /// </summary>
    /// <seealso cref="RunStatus.Failed"/>
    public enum RunFailureKind
    {
        /// <summary>
        /// The model returned an error.
        /// </summary>
        /// <seealso cref="RunFailureKind"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="RunRecord"/>
        [JsonStringEnumMemberName("model_error")]
        ModelError,
        /// <summary>
        /// A tool returned an error.
        /// </summary>
        /// <seealso cref="RunFailureKind"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="RunRecord"/>
        [JsonStringEnumMemberName("tool_error")]
        ToolError,
        /// <summary>
        /// A call took longer than its time limit.
        /// </summary>
        /// <seealso cref="RunFailureKind"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="RunRecord"/>
        [JsonStringEnumMemberName("timeout")]
        Timeout,
        /// <summary>
        /// A tool input or model output did not match its schema.
        /// </summary>
        /// <seealso cref="RunFailureKind"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="RunRecord"/>
        [JsonStringEnumMemberName("schema_invalid")]
        SchemaInvalid,
        /// <summary>
        /// A token, cost or rate limit was exceeded.
        /// </summary>
        /// <seealso cref="RunFailureKind"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="RunRecord"/>
        [JsonStringEnumMemberName("quota_exceeded")]
        QuotaExceeded,
        /// <summary>
        /// A guardrail or policy blocked the request.
        /// </summary>
        /// <seealso cref="RunFailureKind"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="RunRecord"/>
        [JsonStringEnumMemberName("policy_blocked")]
        PolicyBlocked,
        /// <summary>
        /// An answer failed verification.
        /// </summary>
        /// <seealso cref="RunFailureKind"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="RunRecord"/>
        [JsonStringEnumMemberName("verification_failed")]
        VerificationFailed,
        /// <summary>
        /// The run was stopped before it finished.
        /// </summary>
        /// <seealso cref="RunFailureKind"/>
        /// <seealso cref="ModelTurn"/>
        /// <seealso cref="RunRecord"/>
        [JsonStringEnumMemberName("interrupted")]
        Interrupted,
    }
}
