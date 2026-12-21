namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Decides which tools a user can see, run and approve.
    /// </summary>
    /// <seealso cref="TenantIdentityContext"/>
    public interface IToolAuthorizationEnforcer
    {
        /// <summary>
        /// Removes the tools the user is not allowed to see.
        /// </summary>
        /// <param name="declaredTools">
        /// All declared tools.
        /// </param>
        /// <param name="identity">
        /// The user making the request.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// The tools the user may see.
        /// </returns>
        /// <seealso cref="IToolAuthorizationEnforcer"/>
        /// <seealso cref="ToolDeclaration"/>
        /// <seealso cref="TenantIdentityContext"/>
        Task<IReadOnlyList<ToolDeclaration>> FilterVisibleToolsAsync(IReadOnlyList<ToolDeclaration> declaredTools, TenantIdentityContext identity, CancellationToken ct = default);
        /// <summary>
        /// Checks whether a user may run a tool call.
        /// </summary>
        /// <param name="call">
        /// The call to check.
        /// </param>
        /// <param name="identity">
        /// The user making the request.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// <c>true</c> if the call is allowed.
        /// </returns>
        /// <seealso cref="IToolAuthorizationEnforcer"/>
        /// <seealso cref="ToolCall"/>
        /// <seealso cref="TenantIdentityContext"/>
        Task<bool> AuthorizeExecutionAsync(ToolCall call, TenantIdentityContext identity, CancellationToken ct = default);
        /// <summary>
        /// Checks whether an approver may approve a call started by another user.
        /// </summary>
        /// <param name="toolName">
        /// The tool being approved.
        /// </param>
        /// <param name="initiator">
        /// The user who started the call.
        /// </param>
        /// <param name="approver">
        /// The user asked to approve it.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// <c>true</c> if the approver may approve it.
        /// </returns>
        /// <remarks>
        /// The default implementation allows approval when both users are in the same tenant.
        /// </remarks>
        /// <seealso cref="IToolAuthorizationEnforcer"/>
        /// <seealso cref="TenantIdentityContext"/>
        Task<bool> AuthorizeApprovalAsync(string toolName, TenantIdentityContext initiator, TenantIdentityContext approver, CancellationToken ct = default) =>
            Task.FromResult(initiator.TenantId == approver.TenantId);
        /// <summary>
        /// Evaluates the policy for a call and returns the decision.
        /// </summary>
        /// <param name="call">
        /// The call to check.
        /// </param>
        /// <param name="identity">
        /// The user making the request.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// <see cref="ToolAuthorizationDecisionKind.Approved"/> or
        /// <see cref="ToolAuthorizationDecisionKind.Denied"/> in the default implementation.
        /// </returns>
        /// <remarks>
        /// The default implementation returns <see cref="ToolAuthorizationDecisionKind.Approved"/>
        /// when <see cref="AuthorizeExecutionAsync"/> allows the call.
        /// </remarks>
        /// <seealso cref="IToolAuthorizationEnforcer"/>
        /// <seealso cref="ToolAuthorizationDecisionKind"/>
        /// <seealso cref="ToolCall"/>
        async Task<ToolAuthorizationDecisionKind> EvaluatePolicyAsync(ToolCall call, TenantIdentityContext identity, CancellationToken ct = default) =>
            await AuthorizeExecutionAsync(call, identity, ct).ConfigureAwait(false) ? ToolAuthorizationDecisionKind.Approved : ToolAuthorizationDecisionKind.Denied;
    }
}
