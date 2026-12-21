using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The decision of a tool authorization policy.
    /// </summary>
    /// <seealso cref="IToolAuthorizationEnforcer"/>
    public enum ToolAuthorizationDecisionKind
    {
        /// <summary>
        /// The call may run.
        /// </summary>
        /// <seealso cref="ToolAuthorizationDecisionKind"/>
        /// <seealso cref="IToolAuthorizationEnforcer"/>
        [JsonStringEnumMemberName("approved")] Approved,
        /// <summary>
        /// The call must not run.
        /// </summary>
        /// <seealso cref="ToolAuthorizationDecisionKind"/>
        /// <seealso cref="IToolAuthorizationEnforcer"/>
        [JsonStringEnumMemberName("denied")] Denied,
        /// <summary>
        /// The call may run only after a user approves it.
        /// </summary>
        /// <seealso cref="ToolAuthorizationDecisionKind"/>
        /// <seealso cref="IToolAuthorizationEnforcer"/>
        [JsonStringEnumMemberName("requires_user_approval")] RequiresUserApproval,
    }
}
