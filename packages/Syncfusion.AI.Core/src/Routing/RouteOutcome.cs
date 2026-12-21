namespace Syncfusion.AI.Core;

/// <summary>
/// How a call to a provider ended, as the router and its circuit breaker record it.
/// </summary>
/// <seealso cref="RouteMemoryCircuitBreaker"/>
/// <seealso cref="IRouteEngine"/>
public enum RouteOutcome
{
    /// <summary>
    /// The call succeeded.
    /// </summary>
    /// <seealso cref="RouteOutcome"/>
    Succeeded,

    /// <summary>
    /// The call failed, and repeated failures take the provider out of rotation.
    /// </summary>
    /// <seealso cref="RouteOutcome"/>
    Failed,

    /// <summary>
    /// The call failed for a reason that is not the provider's fault, such as a bad request, so it
    /// does not count towards the circuit breaker.
    /// </summary>
    /// <seealso cref="RouteOutcome"/>
    FailedWithoutBreakerTrip,
}
