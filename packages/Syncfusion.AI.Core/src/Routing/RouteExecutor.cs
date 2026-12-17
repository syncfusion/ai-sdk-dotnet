using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Runs a request against a list of deployments in order, moving to the next one when a call fails
/// or returns an invalid answer.
/// </summary>
/// <remarks>
/// A deployment whose circuit is open is skipped. Each call updates the circuit breaker and the
/// latency average.
/// </remarks>
/// <seealso cref="RouteMemoryCircuitBreaker"/>
/// <seealso cref="RouteLatencyRecord"/>
/// <seealso cref="RouteResponseValidator"/>
public sealed class RouteExecutor
{
    private readonly RouteMemoryCircuitBreaker _circuitBreaker;
    private readonly RouteLatencyRecord _ewma;

    /// <summary>
    /// Creates an executor.
    /// </summary>
    /// <param name="circuitBreaker">
    /// The circuit breaker to use, or <c>null</c> to create one.
    /// </param>
    /// <param name="ewma">
    /// The latency average to update, or <c>null</c> to create one.
    /// </param>
    /// <seealso cref="RouteMemoryCircuitBreaker"/>
    /// <seealso cref="RouteLatencyRecord"/>
    public RouteExecutor(RouteMemoryCircuitBreaker? circuitBreaker = null, RouteLatencyRecord? ewma = null)
    {
        _circuitBreaker = circuitBreaker ?? new RouteMemoryCircuitBreaker();
        _ewma = ewma ?? new RouteLatencyRecord();
    }

    /// <summary>
    /// Gets an answer from the first deployment that gives a valid one.
    /// </summary>
    /// <param name="candidateDeployments">
    /// The deployments to try, in order.
    /// </param>
    /// <param name="invokeAsync">
    /// Calls a deployment and returns its content, finish reason and whether a failure should count
    /// against the circuit breaker.
    /// </param>
    /// <param name="settings">
    /// The JSON the answer must be (<see cref="RouteResponseOptions.ShouldRequireJson"/>,
    /// <see cref="RouteResponseOptions.RequiredJsonProperties"/>), or <c>null</c> for none. Its
    /// other members are filled from each deployment's answer.
    /// </param>
    /// <param name="nowMs">
    /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The outcome. <see cref="RouterExecutionOutcome{T}.RunFailureKind"/> explains the last
    /// failure when no deployment succeeded.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// A required argument is <c>null</c>.
    /// </exception>
    /// <seealso cref="RouteExecutor"/>
    /// <seealso cref="RouterExecutionOutcome{T}"/>
    /// <seealso cref="RouteChatResponse"/>
    public async Task<RouterExecutionOutcome<string>> ExecuteChatAsync(
        IReadOnlyList<string> candidateDeployments,
        Func<string, CancellationToken, Task<RouteChatResponse>> invokeAsync,
        RouteResponseOptions? settings = null,
        long? nowMs = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(candidateDeployments);
        ArgumentNullException.ThrowIfNull(invokeAsync);
        var attempts = 0;
        string? lastFailure = "no_eligible_deployments";

        foreach (var deploymentId in candidateDeployments)
        {
            if (!_circuitBreaker.TryAllowRequest(deploymentId, nowMs))
            {
                lastFailure = "circuit_open";
                continue;
            }

            attempts++;
            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                var (content, finishReason, _) = await invokeAsync(deploymentId, ct).ConfigureAwait(false);
                var validation = RouteResponseValidator.Validate(
                    content,
                    new RouteResponseOptions
                    {
                        FinishReason = finishReason,
                        ShouldRequireJson = settings?.ShouldRequireJson == true,
                        RequiredJsonProperties = settings?.RequiredJsonProperties,
                    });
                if (!validation.IsValid)
                {
                    _circuitBreaker.Record(deploymentId, RouteOutcome.Failed, nowMs);
                    lastFailure = validation.RunFailureKind;
                    continue;
                }

                _circuitBreaker.Record(deploymentId, RouteOutcome.Succeeded, nowMs);
                _ewma.Observe(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
                return new RouterExecutionOutcome<string>(true, content, deploymentId, attempts);
            }
            catch (OperationCanceledException)
            {
                _circuitBreaker.Record(deploymentId, ct.IsCancellationRequested ? RouteOutcome.FailedWithoutBreakerTrip : RouteOutcome.Failed, nowMs);
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                var trips = !ex.Message.Contains("400", StringComparison.Ordinal) && !ex.Message.Contains("invalid_request", StringComparison.OrdinalIgnoreCase);
                _circuitBreaker.Record(deploymentId, trips ? RouteOutcome.Failed : RouteOutcome.FailedWithoutBreakerTrip, nowMs);
                lastFailure = ex.Message;
            }
        }

        return new RouterExecutionOutcome<string>(false, null, null, attempts, lastFailure);
    }

    /// <summary>
    /// Streams an answer from the first deployment that works.
    /// </summary>
    /// <param name="candidateDeployments">
    /// The deployments to try, in order.
    /// </param>
    /// <param name="streamFactory">
    /// Starts a stream of text chunks from a deployment.
    /// </param>
    /// <param name="nowMs">
    /// Current time in Unix milliseconds, or <c>null</c> to use the system clock.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The outcome, with the chunks that were received.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// A required argument is <c>null</c>.
    /// </exception>
    /// <seealso cref="RouteExecutor"/>
    /// <seealso cref="RouterExecutionOutcome{T}"/>
    public async Task<RouterExecutionOutcome<IReadOnlyList<string>>> ExecuteStreamAsync(
        IReadOnlyList<string> candidateDeployments,
        Func<string, CancellationToken, IAsyncEnumerable<string>> streamFactory,
        long? nowMs = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(candidateDeployments);
        ArgumentNullException.ThrowIfNull(streamFactory);
        var attempts = 0;
        string? lastFailure = "no_eligible_deployments";

        foreach (var deploymentId in candidateDeployments)
        {
            if (!_circuitBreaker.TryAllowRequest(deploymentId, nowMs))
            {
                lastFailure = "circuit_open";
                continue;
            }

            attempts++;
            var chunks = new List<string>();
            var firstTokenEmitted = false;
            try
            {
                await foreach (var chunk in streamFactory(deploymentId, ct).WithCancellation(ct).ConfigureAwait(false))
                {
                    firstTokenEmitted = true;
                    chunks.Add(chunk);
                }
                _circuitBreaker.Record(deploymentId, RouteOutcome.Succeeded, nowMs);
                return new RouterExecutionOutcome<IReadOnlyList<string>>(true, chunks, deploymentId, attempts);
            }
            catch (OperationCanceledException)
            {
                _circuitBreaker.Record(deploymentId, ct.IsCancellationRequested ? RouteOutcome.FailedWithoutBreakerTrip : RouteOutcome.Failed, nowMs);
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _circuitBreaker.Record(deploymentId, RouteOutcome.Failed, nowMs);
                lastFailure = ex.Message;
                if (!RouteResponseValidator.CanFailoverStream(firstTokenEmitted ? RouteStreamProgress.AfterFirstByte : RouteStreamProgress.BeforeFirstByte))
                {
                    // Mid-stream failure after first token: do NOT failover
                    return new RouterExecutionOutcome<IReadOnlyList<string>>(false, chunks, deploymentId, attempts, "stream_aborted_after_first_token");
                }
            }
        }

        return new RouterExecutionOutcome<IReadOnlyList<string>>(false, null, null, attempts, lastFailure);
    }
}
