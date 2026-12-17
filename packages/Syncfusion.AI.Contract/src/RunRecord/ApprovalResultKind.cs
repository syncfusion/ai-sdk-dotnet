namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The decision made on a tool approval request.
    /// </summary>
    /// <seealso cref="ApprovalEvent"/>
    public enum ApprovalResultKind
    {
        /// <summary>
        /// The call may run.
        /// </summary>
        /// <seealso cref="ApprovalResultKind"/>
        /// <seealso cref="ApprovalEvent"/>
        Approved,
        /// <summary>
        /// The call must not run.
        /// </summary>
        /// <seealso cref="ApprovalResultKind"/>
        /// <seealso cref="ApprovalEvent"/>
        Denied,
    }
}
