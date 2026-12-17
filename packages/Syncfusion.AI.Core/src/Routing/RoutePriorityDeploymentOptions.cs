using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// One model deployment that <see cref="RoutePriorityAffinityEngine"/> can choose.
/// </summary>
/// <param name="DeploymentId">
/// Deployment identifier. Required.
/// </param>
/// <param name="ModelName">
/// The model the deployment serves. Required.
/// </param>
/// <param name="Provider">
/// The provider that hosts it. Required.
/// </param>
/// <param name="Priority">
/// Tier number. Lower numbers are tried first. Default: 0.
/// </param>
/// <param name="Weight">
/// Share of traffic within a tier. Default: 1.
/// </param>
/// <param name="IsEnabled">
/// <c>false</c> to take the deployment out of rotation. Default: <c>true</c>.
/// </param>
/// <seealso cref="RoutePriorityAffinityEngine"/>
public sealed record RoutePriorityDeploymentOptions(
    string DeploymentId,
    string ModelName,
    string Provider,
    int Priority = 0,
    int Weight = 1,
    bool IsEnabled = true);
