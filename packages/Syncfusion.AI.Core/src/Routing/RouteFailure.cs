namespace Syncfusion.AI.Core;

/// <summary>
/// What is known about a failed provider call.
/// </summary>
/// <param name="ErrorClass">
/// Error category, or <c>null</c>. Default: <c>null</c>.
/// </param>
/// <param name="StatusCode">
/// HTTP status code, or <c>null</c>. Default: <c>null</c>.
/// </param>
/// <param name="RetryAfterSeconds">
/// Seconds the provider asked to wait, or <c>null</c>. Default: <c>null</c>.
/// </param>
/// <seealso cref="IRouteEngine"/>
/// <seealso cref="RouteOutcome"/>
public sealed record RouteFailure(string? ErrorClass = null, int? StatusCode = null, int? RetryAfterSeconds = null);
