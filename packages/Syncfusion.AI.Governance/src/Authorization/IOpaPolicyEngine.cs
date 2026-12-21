using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Pluggable external OPA policy engine adapter for full Rego policies beyond the built-in Rego
/// subset.
/// </summary>
/// <seealso cref="SfToolAuthorization"/>
public interface IOpaPolicyEngine
{
    /// <summary>
    /// Evaluates the policy of a tool call.
    /// </summary>
    /// <param name="toolName">
    /// The tool.
    /// </param>
    /// <param name="arguments">
    /// The call's arguments.
    /// </param>
    /// <param name="identity">
    /// The user.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The decision.
    /// </returns>
    /// <seealso cref="IOpaPolicyEngine"/>
    Task<ToolAuthorizationDecisionKind> EvaluateAsync(string toolName, JsonElement arguments, TenantIdentityContext identity, CancellationToken ct = default);
}
