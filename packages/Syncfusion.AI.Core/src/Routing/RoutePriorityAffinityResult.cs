using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The result of choosing a deployment.
/// </summary>
/// <param name="IsSuccessful">
/// <c>true</c> if a deployment was chosen.
/// </param>
/// <param name="DeploymentId">
/// The chosen deployment, or <c>null</c>.
/// </param>
/// <param name="Provider">
/// The provider of the chosen deployment, or <c>null</c>.
/// </param>
/// <param name="PriorityTier">
/// The tier the deployment was chosen from, or <c>null</c>.
/// </param>
/// <param name="IsSessionAffinityUsed">
/// <c>true</c> if the session's earlier deployment was reused.
/// </param>
/// <param name="FailoverAttempts">
/// Number of deployments that were excluded by the caller.
/// </param>
/// <param name="AffinityKey">
/// The key the session is pinned under, or <c>null</c> when no session was given.
/// </param>
/// <seealso cref="RoutePriorityAffinityEngine"/>
public sealed record RoutePriorityAffinityResult(
    bool IsSuccessful,
    string? DeploymentId,
    string? Provider,
    int? PriorityTier,
    bool IsSessionAffinityUsed,
    int FailoverAttempts,
    string? AffinityKey);
