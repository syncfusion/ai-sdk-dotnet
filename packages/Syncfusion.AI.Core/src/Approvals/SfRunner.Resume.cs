using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The resume members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// Continues a paused run with a person's decision and returns the result of the resumed
    /// segment, as <see cref="GenerateAsync(string, RunOptions?, CancellationToken)"/> does.
    /// A run that pauses again resolves with <c>RunResult.IsPaused</c> set.
    /// </summary>
    /// <param name="request">
    /// The paused run, the call and the decision.
    /// </param>
    /// <param name="options">
    /// Per-run options, or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// The result of the resumed segment.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The run is not paused for that tool call.
    /// </exception>
    /// <example>
    /// <code>
    /// var paused = await runner.GenerateAsync("Refund order 42", new RunOptions { RunId = "run-1"
    /// });
    /// if (paused.IsPaused)
    /// {
    ///     var done = await runner.ResumeAsync(new ResumeRequest("run-1",
    ///         paused.Record.PendingApprovals![0].ToolCallId, IsApproved: true));
    ///     Console.WriteLine(done.Text);
    /// }
    /// </code>
    /// </example>
    /// <seealso cref="SfRunner"/>
    /// <seealso cref="ResumeRequest"/>
    /// <seealso cref="RunOptions"/>
    public Task<RunResult> ResumeAsync(ResumeRequest request, RunOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return CollectResultAsync(
            ResumeStreamingCoreAsync(request, options, cancellationToken),
            cancellationToken, OutputOf(options), options?.ShouldIncludeRawUsage);
    }

    /// <summary>
    /// Continues a paused run and returns a stream, as
    /// <see cref="Stream(string, RunOptions?, CancellationToken)"/> does for a new run:
    /// iterate <see cref="RunStreamResult.FullStream"/> or
    /// <see cref="RunStreamResult.TextStream"/>, or await <see cref="RunStreamResult.Result"/>.
    /// </summary>
    /// <param name="request">
    /// The paused run, the call and the decision.
    /// </param>
    /// <param name="options">
    /// Per-run options, or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// The stream.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    /// <seealso cref="RunStreamResult"/>
    /// <seealso cref="ResumeRequest"/>
    public RunStreamResult ResumeStream(ResumeRequest request, RunOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureInitialized();
        var hideStepUpdates = !(options?.ShouldEmitStepEvents ?? _stepEvents);
        options = (options ?? new RunOptions()) with { ShouldEmitStepEvents = true };
        var capture = new TurnCapture(options.ShouldIncludeRawUsage ?? _includeRawUsage) { LiveStructured = OutputOf(options) is { Kind: OutputKind.Object or OutputKind.Array } };
        var effectiveOutput = OutputOf(options);
        var collector = new RunResultCollector(effectiveOutput is { Kind: not OutputKind.Text }, capture, effectiveOutput?.UnwrapKey, effectiveOutput);
        var thrown = new System.Runtime.CompilerServices.StrongBox<System.Runtime.ExceptionServices.ExceptionDispatchInfo?>();
        return new RunStreamResult(() =>
        {
            _capture.Value = capture;
            _thrownSink.Value = thrown;
            return ResumeStreamingCoreAsync(request, options, cancellationToken);
        }, collector, () => thrown.Value, cancellationToken, hideStepUpdates, effectiveOutput);
    }

    /// <summary>
    /// Cancels a run that is paused for a tool approval: saves the run as cancelled, then removes
    /// it
    /// from the paused runs.
    /// </summary>
    /// <param name="runId">
    /// The paused run.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the store write.
    /// </param>
    /// <returns>
    /// A successful result with the <c>run.cancelled</c> event. <c>run_not_paused</c> when no such
    /// run is paused, so a second call fails. <c>store_write_failed</c> when the store could not
    /// save
    /// the run; the run then stays paused so the call can be repeated.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    /// <seealso cref="PausedRunCancelResult"/>
    public async Task<PausedRunCancelResult> CancelPausedRunAsync(string runId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        EnsureInitialized();
        if (!_paused.TryGetValue(runId, out var run))
            return new PausedRunCancelResult(false, "run_not_paused");

        var record = run.ToRecord(RunStatus.Cancelled, RunFailureKind.Interrupted);
        if (OpsStore is not null)
        {
            try
            {
                await OpsStore.SaveRunAsync(record, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception) when (cancellationToken.IsCancellationRequested is false)
            {
                return new PausedRunCancelResult(false, "store_write_failed");
            }
        }

        if (!_paused.TryRemove(runId, out _))
            return new PausedRunCancelResult(false, "run_not_paused");
        _telemetry?.RunEnded(record);
        return new PausedRunCancelResult(true, Update: EmitUpdate(run, RunUpdateEventKinds.RunCancelled, new { record }));
    }

    /// <summary>
    /// Continues a run that is paused for a tool approval.
    /// </summary>
    /// <param name="runId">
    /// The paused run.
    /// </param>
    /// <param name="toolCallId">
    /// The call waiting for a decision.
    /// </param>
    /// <param name="decision">
    /// Whether the call is approved or denied.
    /// </param>
    /// <param name="options">
    /// Per-run options, or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// The updated run record.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    /// 
    /// <seealso cref="RunOptions"/>
    public Task<RunRecord> ResumeAsync(string runId, string toolCallId, ApprovalDecision decision, RunOptions? options = null, CancellationToken cancellationToken = default) =>
        CollectRecordAsync(ResumeStreamingAsync(runId, toolCallId, decision, options, cancellationToken));

    /// <summary>
    /// Continues a paused run and streams <c>RunUpdate</c> events.
    /// </summary>
    /// <remarks>
    /// Use it after <see cref="RunStreamingAsync"/> or <see cref="Stream"/> ended paused for
    /// approval. It follows the same rules as <see cref="RunStreamingAsync"/>: updates arrive in
    /// order and the last one is the terminal event with the updated record. A failure the run
    /// records ends with <c>run.failed</c>. Enumerate it once.
    /// </remarks>
    /// <param name="runId">
    /// The paused run.
    /// </param>
    /// <param name="toolCallId">
    /// The call waiting for a decision.
    /// </param>
    /// <param name="decision">
    /// Whether the call is approved or denied.
    /// </param>
    /// <param name="options">
    /// Per-run options, or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// A stream of events. The last event carries the updated <c>RunRecord</c>.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    /// 
    /// <seealso cref="RunOptions"/>
    public IAsyncEnumerable<RunUpdate> ResumeStreamingAsync(string runId, string toolCallId, ApprovalDecision decision, RunOptions? options = null, CancellationToken cancellationToken = default) =>
        ResumeStreamingCoreAsync(new ResumeRequest(runId, toolCallId, decision == ApprovalDecision.Approved), options, cancellationToken);

    private async IAsyncEnumerable<RunUpdate> ResumeStreamingCoreAsync(
        ResumeRequest request,
        RunOptions? options,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        EnsureInitialized();
        await foreach (var update in WithCallbacksAsync(
            ResumeStreamingInnerAsync(request, options, cancellationToken),
            options?.UpdateHandler, request.RunId, cancellationToken, OutputOf(options), options?.ShouldEmitStepEvents ?? _stepEvents).ConfigureAwait(false))
            yield return update;
    }

    private async IAsyncEnumerable<RunUpdate> ResumeStreamingInnerAsync(
        ResumeRequest request,
        RunOptions? options,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var update in StreamResumeAsync(request.RunId, request.ToolCallId, request.IsApproved, cancellationToken, request.ApproverIdentity, request.EditedInput, request.Reason, request.Hunks, options?.CallSettings, options?.Tools, options?.UpdateHandler, options).ConfigureAwait(false))
        {
            ObserveUpdate(update);
            yield return update;
        }
    }
}
