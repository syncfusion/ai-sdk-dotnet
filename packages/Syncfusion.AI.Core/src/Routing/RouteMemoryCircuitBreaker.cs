using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Stops calling a model or deployment after repeated failures, then lets one test call through
/// after a wait.
/// </summary>
/// <remarks>
/// After the failure threshold is reached in a row the circuit opens. After the open time passes,
/// the state is half-open
/// and exactly one call is allowed. A success closes the circuit. A failure keeps it open and
/// starts the wait again.
/// </remarks>
/// <example>
/// <code>
/// var breaker = new RouteMemoryCircuitBreaker(failureThreshold: 3, openSeconds: 30);
/// if (breaker.TryAllowRequest("eu-1"))
/// {
///     try { /* call the model */ breaker.Record("eu-1", RouteOutcome.Succeeded); }
///     catch { breaker.Record("eu-1", RouteOutcome.Failed); throw; }
/// }
/// </code>
/// </example>
/// <seealso cref="RouteExecutor"/>
public sealed class RouteMemoryCircuitBreaker
{
    private sealed class BreakerState
    {
        public int ConsecutiveFailures;
        public long OpenedAtMs;
        public bool Open;
        public bool HalfOpenProbeInFlight;
    }

    private readonly long _openWindowMs;
    private readonly int _threshold;
    private readonly object _gate = new();
    private readonly Dictionary<string, BreakerState> _states = new(StringComparer.Ordinal);

    /// <summary>
    /// Creates a breaker.
    /// </summary>
    /// <param name="failureThreshold">
    /// Failures in a row that open the circuit. The minimum is 1. Defaults to 5.
    /// </param>
    /// <param name="openSeconds">
    /// How long the circuit stays open before one test call is allowed. The minimum is 1. Defaults
    /// to 30.
    /// </param>
    /// <seealso cref="ModelPricingEntry"/>
    public RouteMemoryCircuitBreaker(int failureThreshold = 5, int openSeconds = 30)
    {
        _threshold = Math.Max(1, failureThreshold);
        _openWindowMs = Math.Max(1, openSeconds) * 1000L;
    }

    /// <summary>
    /// Gets the state for a model or deployment.
    /// </summary>
    /// <param name="modelOrDeploymentId">
    /// The model or deployment.
    /// </param>
    /// <param name="nowMs">
    /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
    /// </param>
    /// <returns>
    /// The state. An unknown identifier is <see cref="RouteCircuitState.Closed"/>.
    /// </returns>
    /// <seealso cref="RouteMemoryCircuitBreaker"/>
    /// <seealso cref="RouteCircuitState"/>
    public RouteCircuitState GetState(string modelOrDeploymentId, long? nowMs = null)
    {
        var current = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        lock (_gate)
        {
            if (!_states.TryGetValue(modelOrDeploymentId, out var state) || !state.Open)
                return RouteCircuitState.Closed;

            return current - state.OpenedAtMs >= _openWindowMs
                ? RouteCircuitState.HalfOpen
                : RouteCircuitState.Open;
        }
    }

    /// <summary>
    /// Asks whether a call may be made now.
    /// </summary>
    /// <param name="modelOrDeploymentId">
    /// The model or deployment.
    /// </param>
    /// <param name="nowMs">
    /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
    /// </param>
    /// <returns>
    /// <c>true</c> when the circuit is closed, or when it is half-open and no test call is already
    /// running. A <c>true</c>
    /// answer in the half-open state reserves the test call.
    /// </returns>
    /// <seealso cref="RouteMemoryCircuitBreaker"/>
    public bool TryAllowRequest(string modelOrDeploymentId, long? nowMs = null)
    {
        var current = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        lock (_gate)
        {
            if (!_states.TryGetValue(modelOrDeploymentId, out var state) || !state.Open)
                return true;

            if (current - state.OpenedAtMs < _openWindowMs)
                return false;

            if (state.HalfOpenProbeInFlight)
                return false;

            state.HalfOpenProbeInFlight = true;
            return true;
        }
    }

    /// <summary>
    /// Records the result of a call.
    /// </summary>
    /// <param name="modelOrDeploymentId">
    /// The model or deployment.
    /// </param>
    /// <param name="outcome">
    /// How the call ended. <see cref="RouteOutcome.FailedWithoutBreakerTrip"/> ignores a failure
    /// that is not the provider's fault, such as a bad request.
    /// </param>
    /// <param name="nowMs">
    /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
    /// </param>
    /// <seealso cref="RouteMemoryCircuitBreaker"/>
    /// <seealso cref="RouteOutcome"/>
    public void Record(string modelOrDeploymentId, RouteOutcome outcome, long? nowMs = null)
    {
        var success = outcome == RouteOutcome.Succeeded;
        var tripsCircuitBreaker = outcome != RouteOutcome.FailedWithoutBreakerTrip;
        var current = nowMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        lock (_gate)
        {
            if (!success && !tripsCircuitBreaker)
            {
                if (_states.TryGetValue(modelOrDeploymentId, out var existing))
                    existing.HalfOpenProbeInFlight = false;
                return;
            }

            if (!_states.TryGetValue(modelOrDeploymentId, out var state))
            {
                state = new BreakerState();
                _states[modelOrDeploymentId] = state;
            }

            if (success)
            {
                state.Open = false;
                state.ConsecutiveFailures = 0;
                state.HalfOpenProbeInFlight = false;
            }
            else
            {
                state.HalfOpenProbeInFlight = false;
                state.ConsecutiveFailures++;
                if (state.ConsecutiveFailures >= _threshold)
                {
                    state.Open = true;
                    state.OpenedAtMs = current;
                }
            }
        }
    }
}
