using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Why a tool call needs approval. The wire names use underscores: <c>low_confidence</c>,
    /// <c>approval_policy</c>.
    /// </summary>
    /// <seealso cref="ApprovalRequest"/>
    /// <seealso cref="ApprovalEvent"/>
    public enum ApprovalReason
    {
        /// <summary>
        /// The low-confidence review gate raised the approval.
        /// </summary>
        /// <seealso cref="ApprovalReason"/>
        [JsonStringEnumMemberName("low_confidence")]
        LowConfidence,
        /// <summary>
        /// The <c>toolApproval</c> policy raised the approval.
        /// </summary>
        /// <seealso cref="ApprovalReason"/>
        [JsonStringEnumMemberName("approval_policy")]
        ApprovalPolicy,
    }
}
