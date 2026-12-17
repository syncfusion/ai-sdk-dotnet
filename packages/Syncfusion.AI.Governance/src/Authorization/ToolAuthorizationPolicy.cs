using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance
{

    /// <summary>
    /// The rules that decide who may see, run and approve one tool.
    /// </summary>
    /// <param name="ToolName">
    /// The tool the policy applies to.
    /// </param>
    /// <param name="RequiredRoles">
    /// Roles of which the user needs at least one, or <c>null</c> for no role requirement.
    /// </param>
    /// <param name="RequiredClaims">
    /// Claims the user must have, or <c>null</c>.
    /// </param>
    /// <param name="ArgumentValidator">
    /// Returns <c>false</c> to reject the call based on its arguments, or <c>null</c>.
    /// </param>
    /// <param name="ApprovalRole">
    /// Role needed to approve a call, or <c>null</c>.
    /// </param>
    /// <param name="IsSelfApprovalAllowed">
    /// <c>true</c> when the person who started a call may also approve it. The default is
    /// <c>false</c>: self-approval is denied unless the policy opts in.
    /// </param>
    /// <param name="PolicyEvaluator">
    /// Custom evaluator that returns a <c>ToolAuthorizationDecisionKind</c>, or <c>null</c>.
    /// </param>
    /// <param name="ShouldExposeViaMcp">
    /// <c>true</c> to make the tool available through MCP.
    /// </param>
    /// <param name="RegoPolicyText">
    /// Rego policy source, or <c>null</c>.
    /// </param>
    /// <param name="RegoSubsetPolicyText">
    /// Policy in the supported Rego subset, or <c>null</c>. Takes precedence over
    /// <paramref name="RegoPolicyText"/>.
    /// </param>
    /// <param name="IsMcpApprovalSkipped">
    /// <c>true</c> to opt the tool out of the approval an MCP call needs by default. The default is
    /// <c>false</c>: a tool called through the MCP server waits for a person's approval.
    /// </param>
    /// <seealso cref="SfToolAuthorization"/>
    public sealed record ToolAuthorizationPolicy(
        string ToolName,
        IReadOnlySet<string>? RequiredRoles = null,
        IReadOnlyDictionary<string, string>? RequiredClaims = null,
        Func<TenantIdentityContext, JsonElement, CancellationToken, Task<bool>>? ArgumentValidator = null,
        string? ApprovalRole = null,
        bool IsSelfApprovalAllowed = false,
        Func<TenantIdentityContext, JsonElement, CancellationToken, Task<ToolAuthorizationDecisionKind>>? PolicyEvaluator = null,
        bool ShouldExposeViaMcp = false,
        string? RegoPolicyText = null,
        string? RegoSubsetPolicyText = null,
        bool IsMcpApprovalSkipped = false)
    {
        /// <summary>
        /// Gets the Rego policy to evaluate: <c>RegoSubsetPolicyText</c> when set, otherwise
        /// <c>RegoPolicyText</c>.
        /// </summary>
        /// <seealso cref="ToolAuthorizationPolicy"/>
        public string? EffectiveRegoSubsetPolicyText =>
            !string.IsNullOrWhiteSpace(RegoSubsetPolicyText) ? RegoSubsetPolicyText : RegoPolicyText;
    }
}
