namespace Syncfusion.AI.Governance;

/// <summary>
/// The state of an approval.
/// </summary>
/// <seealso cref="ApprovalDecisionRecord"/>
public enum ApprovalDecisionStatus
{
    /// <summary>
    /// Waiting for a decision.
    /// </summary>
    /// <seealso cref="ApprovalDecisionStatus"/>
    /// <seealso cref="ApprovalDecisionRecord"/>
    Pending,
    /// <summary>
    /// Approved and not yet used.
    /// </summary>
    /// <seealso cref="ApprovalDecisionStatus"/>
    /// <seealso cref="ApprovalDecisionRecord"/>
    Approved,
    /// <summary>
    /// Denied.
    /// </summary>
    /// <seealso cref="ApprovalDecisionStatus"/>
    /// <seealso cref="ApprovalDecisionRecord"/>
    Denied,
    /// <summary>
    /// Approved and already used.
    /// </summary>
    /// <seealso cref="ApprovalDecisionStatus"/>
    /// <seealso cref="ApprovalDecisionRecord"/>
    Consumed,
    /// <summary>
    /// The time to decide has passed.
    /// </summary>
    /// <seealso cref="ApprovalDecisionStatus"/>
    /// <seealso cref="ApprovalDecisionRecord"/>
    Expired,
}
