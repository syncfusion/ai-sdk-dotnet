namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The values of <c>Reason</c> on <see cref="ApprovalRequest"/> and
    /// <see cref="ApprovalEvent"/>.
    /// </summary>
    /// <seealso cref="RunError"/>
    public static class PendingApprovalReason
    {
        /// <summary>
        /// The low-confidence review gate raised the approval.
        /// </summary>
        /// <seealso cref="PendingApprovalReason"/>
        public const string LowConfidence = "low_confidence";

        /// <summary>
        /// The <c>toolApproval</c> policy raised the approval.
        /// </summary>
        /// <seealso cref="PendingApprovalReason"/>
        public const string ApprovalPolicy = "approval_policy";
    }
}
