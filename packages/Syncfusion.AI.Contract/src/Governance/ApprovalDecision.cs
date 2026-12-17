namespace Syncfusion.AI.Contract;

/// <summary>
/// The answer a person gives to a tool call that waits for approval.
/// </summary>
/// <seealso cref="IToolAuthorizationEnforcer"/>
public enum ApprovalDecision
{
    /// <summary>
    /// The person approved the call.
    /// </summary>
    /// <seealso cref="ApprovalDecision"/>
    Approved,

    /// <summary>
    /// The person denied the call.
    /// </summary>
    /// <seealso cref="ApprovalDecision"/>
    Denied,
}
