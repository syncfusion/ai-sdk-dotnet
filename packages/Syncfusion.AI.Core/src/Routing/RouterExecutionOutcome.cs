using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The result of running a request across several deployments.
/// </summary>
/// <typeparam name="T">
/// The type of the value that was produced.
/// </typeparam>
/// <param name="IsSuccessful">
/// <c>true</c> if a deployment produced a valid answer.
/// </param>
/// <param name="Value">
/// The answer, or <c>null</c>.
/// </param>
/// <param name="SelectedDeploymentId">
/// The deployment that produced the answer, or <c>null</c>.
/// </param>
/// <param name="Attempts">
/// Number of deployments that were tried.
/// </param>
/// <param name="RunFailureKind">
/// Why the last attempt failed, or <c>null</c> on success.
/// </param>
/// <seealso cref="RouteExecutor"/>
public sealed record RouterExecutionOutcome<T>(
    bool IsSuccessful,
    T? Value,
    string? SelectedDeploymentId,
    int Attempts,
    string? RunFailureKind = null);
