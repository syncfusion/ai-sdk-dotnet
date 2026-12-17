using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Pluggable OPA (Open Policy Agent) Rego policy evaluator bridge for SfToolAuthorization.
/// </summary>
internal sealed class OpaPolicyEngineAdapter
{
    private readonly Func<TenantIdentityContext, ToolDeclaration, JsonElement?, (bool Allowed, bool RequiresApproval, string? Reason)> _evaluator;
    private readonly bool _hasHostEvaluator;

    /// <summary>
    /// Creates the adapter.
    /// </summary>
    /// <param name="evaluator">
    /// Decides whether a tool call is allowed, or <c>null</c> to use the built-in rules.
    /// </param>
    public OpaPolicyEngineAdapter(
        Func<TenantIdentityContext, ToolDeclaration, JsonElement?, (bool Allowed, bool RequiresApproval, string? Reason)>? evaluator = null)
    {
        _hasHostEvaluator = evaluator is not null;
        _evaluator = evaluator ?? DefaultRegoEvaluator;
    }

    /// <summary>
    /// Gets whether a host evaluator decides. Without one, the built-in rule decides, which is
    /// <c>not_evaluated</c> with the reason
    /// <c>rules_fallback</c>, and its reasons start with <c>rules.opa:</c>.
    /// </summary>
    public GuardrailEvaluationState EvaluationState =>
        _hasHostEvaluator ? GuardrailEvaluationState.Evaluated : GuardrailEvaluationState.CreateNotEvaluated(GuardrailNotEvaluatedCodes.RulesFallback);

    /// <summary>
    /// Evaluates the policy of a tool call.
    /// </summary>
    /// <param name="identity">
    /// The user.
    /// </param>
    /// <param name="declaration">
    /// The tool.
    /// </param>
    /// <param name="arguments">
    /// The call's arguments, or <c>null</c>.
    /// </param>
    /// <returns>
    /// Whether the call is allowed, whether it needs approval, and the reason.
    /// </returns>
    public (bool Allowed, bool RequiresApproval, string? Reason) EvaluatePolicy(
        TenantIdentityContext identity,
        ToolDeclaration declaration,
        JsonElement? arguments = null) =>
        _evaluator(identity, declaration, arguments);

    private static (bool Allowed, bool RequiresApproval, string? Reason) DefaultRegoEvaluator(
        TenantIdentityContext identity,
        ToolDeclaration declaration,
        JsonElement? arguments)
    {
        if (string.IsNullOrWhiteSpace(identity.TenantId))
            return (false, false, "rules.opa:deny:missing_tenant_id");
        if (declaration.Reversibility == ToolReversibilityKind.IrreversibleExternal
            && !identity.Roles.Contains("admin", StringComparer.OrdinalIgnoreCase))
        {
            return (true, true, "rules.opa:require_approval:destructive_non_admin");
        }
        return (true, declaration.RequiresApproval, null);
    }
}
