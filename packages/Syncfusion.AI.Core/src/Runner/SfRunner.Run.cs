using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The run members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// Runs the agent on a request and waits for it to finish or pause.
    /// </summary>
    /// <param name="input">
    /// The user's request.
    /// </param>
    /// <param name="options">
    /// Per-run options (run id, thread, scope, instructions, ephemeral), or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// The final run record. The run may be paused, with <c>RunRecord.PendingApprovals</c> set,
    /// when a tool needs approval.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    /// <seealso cref="RunOptions"/>
    public Task<RunRecord> RunAsync(string input, RunOptions? options = null, CancellationToken cancellationToken = default) =>
        CollectRecordAsync(RunStreamingAsync(input, options, cancellationToken));

    private static async Task<RunRecord> CollectRecordAsync(IAsyncEnumerable<RunUpdate> updates)
    {
        RunRecord? terminal = null;
        await foreach (var update in updates.ConfigureAwait(false))
        {
            if (update.EventKind is RunUpdateEventKinds.RunPaused
                or RunUpdateEventKinds.RunCompleted
                or RunUpdateEventKinds.RunFailed
                or RunUpdateEventKinds.RunCancelled)
            {
                terminal = JsonSerializer.Deserialize<RunRecord>(update.Payload.GetProperty("record").GetRawText(), JsonWireFormat.Options);
            }
        }
        return terminal ?? throw new InvalidOperationException("Streaming run ended without a terminal event.");
    }

    /// <summary>
    /// Runs the agent on a request and returns the answer directly: text, tool calls, tool results,
    /// usage, finish reason, steps and output.
    /// </summary>
    /// <remarks>
    /// A run that pauses for approval returns with <c>RunResult.IsPaused</c> set; continue it with
    /// <see cref="ResumeAsync(ResumeRequest, RunOptions?, CancellationToken)"/>. A provider or
    /// limit failure throws <c>AIException</c> and a cancelled run throws
    /// <c>RunCanceledException</c>; other failures return: read <c>RunResult.Error</c>.
    /// </remarks>
    /// <param name="input">
    /// The user's request.
    /// </param>
    /// <param name="options">
    /// Per-run options, or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// The result of the run.
    /// </returns>
    /// <example>
    /// <code>
    /// var result = await runner.GenerateAsync("What is the capital of Italy?");
    /// Console.WriteLine(result.Text);
    /// </code>
    /// </example>
    /// <seealso cref="SfRunner"/>
    /// <seealso cref="RunOptions"/>
    public Task<RunResult> GenerateAsync(string input, RunOptions? options = null, CancellationToken cancellationToken = default) =>
        CollectResultAsync(RunStreamingAsync(input, options, cancellationToken), cancellationToken, OutputOf(options), options?.ShouldIncludeRawUsage);

    /// <summary>
    /// Runs the agent on a multi-turn conversation and returns the answer directly.
    /// </summary>
    /// <param name="messages">
    /// The conversation. The last user message is the request.
    /// </param>
    /// <param name="options">
    /// Per-run options, or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// The result of the run.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    /// <seealso cref="RunOptions"/>
    public Task<RunResult> GenerateAsync(IReadOnlyList<RunMessage> messages, RunOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(messages);
        return CollectResultAsync(RunStreamingAsync(messages, options, cancellationToken), cancellationToken, OutputOf(options), options?.ShouldIncludeRawUsage);
    }

    /// <summary>
    /// Runs the agent and returns a stream: <see cref="RunStreamResult.Updates"/>,
    /// <see cref="RunStreamResult.TextStream"/> and
    /// <see cref="RunStreamResult.Result"/> share one run, which starts on the first read of any of
    /// them.
    /// </summary>
    /// <remarks>
    /// There are two streaming styles. <c>Stream</c> returns a <see cref="RunStreamResult"/> that
    /// offers several views of one run (updates, text, typed events, the final result).
    /// <see cref="RunStreamingAsync"/> returns the raw <c>RunUpdate</c> sequence for a
    /// single reader. Both run the same agent loop.
    /// <para>
    /// Each of <see cref="RunStreamResult.Updates"/> and <see cref="RunStreamResult.TextStream"/>
    /// can be read once. The final usage and finish reason are on the
    /// <c>RunResult</c> that <see cref="RunStreamResult.Result"/> returns. When the run
    /// pauses for approval, the result has <c>IsPaused</c> set; continue it with
    /// <see cref="ResumeStreamingAsync"/> or <c>ResumeAsync</c>.
    /// </para>
    /// <para>
    /// Cancelling <paramref name="cancellationToken"/> makes <see cref="RunStreamResult.Result"/>
    /// throw <c>RunCanceledException</c>. A provider or limit failure throws <c>AIException</c>
    /// from <see cref="RunStreamResult.Result"/>; other failures return a result whose
    /// <c>Error</c> is set.
    /// </para>
    /// </remarks>
    /// <param name="input">
    /// The user's request.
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
    /// <example>
    /// <code>
    /// var stream = runner.Stream("Say hello");
    /// await foreach (var piece in stream.TextStream) Console.Write(piece);
    /// var usage = (await stream.Result).Usage;
    /// </code>
    /// </example>
    /// <seealso cref="SfRunner"/>
    /// <seealso cref="RunStreamResult"/>
    /// <seealso cref="RunOptions"/>
    /// <seealso cref="RunStreamingAsync"/>
    public RunStreamResult Stream(string input, RunOptions? options = null, CancellationToken cancellationToken = default) =>
        StreamCore(input, options, null, cancellationToken);

    private RunStreamResult StreamCore(string input, RunOptions? options, IReadOnlyList<RunMessage>? messages, CancellationToken cancellationToken)
    {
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
            return RunStreamingWithMessagesAsync(input, messages, options, cancellationToken);
        }, collector, () => thrown.Value, cancellationToken, hideStepUpdates, effectiveOutput);
    }

    /// <summary>
    /// Starts a run that is not recorded in the conversation store (for example an inline editor
    /// draft).
    /// </summary>
    /// <param name="userText">
    /// The user's request.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// The finished or paused run record.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    public Task<RunRecord> RunEphemeralAsync(string userText, CancellationToken cancellationToken = default) =>
        RunAsync(userText, new RunOptions { IsEphemeral = true }, cancellationToken);

    /// <summary>
    /// Runs the agent on a multi-turn conversation and waits for it to finish or pause.
    /// </summary>
    /// <param name="messages">
    /// The conversation. The last user message is the request.
    /// </param>
    /// <param name="options">
    /// Per-run options (run id, thread, scope, instructions, ephemeral), or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// The final run record.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    /// <seealso cref="RunOptions"/>
    public Task<RunRecord> RunAsync(IReadOnlyList<RunMessage> messages, RunOptions? options = null, CancellationToken cancellationToken = default) =>
        CollectRecordAsync(RunStreamingAsync(messages, options, cancellationToken));

    /// <summary>
    /// Runs the agent and streams <c>RunUpdate</c> events as the run progresses.
    /// </summary>
    /// <remarks>
    /// This is the raw style for a single reader; <see cref="Stream"/> is the style with several
    /// views of one run.
    /// <para>
    /// Updates arrive in the order the run produced them, and the last one is the terminal
    /// event. A run that is cancelled through <paramref name="cancellationToken"/> ends with
    /// <c>run.cancelled</c>; a failure the run records ends with <c>run.failed</c>. The final
    /// usage and finish reason are in the record on the terminal event.
    /// A run that needs approval ends with <c>run.paused</c>; continue it with
    /// <see cref="ResumeStreamingAsync"/>.
    /// </para>
    /// <para>
    /// Enumerate the sequence once. Disposing the enumerator early (for example by leaving an
    /// <c>await foreach</c> with <c>break</c>) releases the run's steering channel.
    /// </para>
    /// </remarks>
    /// <param name="input">
    /// The user's request.
    /// </param>
    /// <param name="options">
    /// Per-run options (run id, thread, scope, instructions, ephemeral), or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// A stream of events. The last event is one of <c>run.completed</c>, <c>run.failed</c>,
    /// <c>run.cancelled</c> or
    /// <c>run.paused</c>, and its payload carries the final <c>RunRecord</c>.
    /// </returns>
    /// <example>
    /// <code>
    /// await foreach (var update in runner.RunStreamingAsync("Hello"))
    /// {
    ///     if (update.EventKind == RunUpdateEventKinds.TextDelta)
    ///         Console.Write(update.Payload.GetProperty("text").GetString());
    /// }
    /// </code>
    /// </example>
    /// <seealso cref="SfRunner"/>
    /// <seealso cref="RunOptions"/>
    /// <seealso cref="Stream"/>
    /// <seealso cref="RunStreamResult"/>
    public IAsyncEnumerable<RunUpdate> RunStreamingAsync(string input, RunOptions? options = null, CancellationToken cancellationToken = default) =>
        RunStreamingWithMessagesAsync(input, null, options, cancellationToken);

    /// <summary>
    /// Runs the agent on a multi-turn conversation and streams <c>RunUpdate</c> events as the run
    /// progresses, as <see cref="RunStreamingAsync(string, RunOptions?, CancellationToken)"/> does.
    /// </summary>
    /// <param name="messages">
    /// The conversation. The last user message is the request.
    /// </param>
    /// <param name="options">
    /// Per-run options (run id, thread, scope, instructions, ephemeral), or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// A stream of events. The last event carries the final <c>RunRecord</c>.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    /// <seealso cref="RunOptions"/>
    public IAsyncEnumerable<RunUpdate> RunStreamingAsync(IReadOnlyList<RunMessage> messages, RunOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(messages);
        var prompt = messages.LastOrDefault(m => m.Role == RunMessageKind.User)?.Text ?? messages.LastOrDefault()?.Text ?? "";
        return RunStreamingWithMessagesAsync(prompt, messages, options, cancellationToken);
    }

    private async IAsyncEnumerable<RunUpdate> RunStreamingWithMessagesAsync(
        string input,
        IReadOnlyList<RunMessage>? messages,
        RunOptions? options,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        EnsureInitialized();
        await foreach (var update in WithCallbacksAsync(
            RunStreamingCoreAsync(input, messages, options, cancellationToken),
            options?.UpdateHandler, null, cancellationToken, OutputOf(options), options?.ShouldEmitStepEvents ?? _stepEvents).ConfigureAwait(false))
            yield return update;
    }

    private async IAsyncEnumerable<RunUpdate> RunStreamingCoreAsync(
        string input,
        IReadOnlyList<RunMessage>? messages,
        RunOptions? options,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var runId = options?.RunId;
        var threadId = options?.ThreadId;
        var scope = options?.Scope;
        var instructions = options?.Instructions;
        var ephemeral = options?.IsEphemeral ?? false;
        string? steerableRunId = null;
        try
        {
            await foreach (var update in StreamRunAsync(input, runId, threadId, scope, cancellationToken, messages, ephemeral, instructions, callSettings: options?.CallSettings, stepEvents: options?.ShouldEmitStepEvents, runTools: options?.Tools, stopWhen: options?.StopWhen, output: OutputOf(options), timeout: options?.Timeout, callbacks: options?.UpdateHandler, runOptions: options).ConfigureAwait(false))
            {
                if (steerableRunId is null)
                {
                    steerableRunId = update.RunId;
                    OpenSteering(steerableRunId);
                }
                ObserveUpdate(update);
                yield return update;
            }
        }
        finally
        {
            if (steerableRunId is not null) CloseSteering(steerableRunId);
        }
    }

    /// <summary>
    /// Gives a run the contexts, hooks and limits of its options. A resume passes them again; none
    /// of them is recorded.
    /// </summary>
    private void BindRunOptions(RunState run, RunOptions? options)
    {
        run.RuntimeContext = options?.RuntimeContext;
        run.ToolsContext = options?.ToolsContext;
        run.PrepareStep = options?.PrepareStep ?? _prepareStep;
        run.ActiveTools = options?.ActiveTools;
        run.ToolApproval = options?.ToolApproval ?? _toolApproval;
        run.ToolCallConcurrency = options?.ToolCallConcurrency is { } concurrency ? ValidateConcurrency(concurrency) : _toolCallConcurrency;
        run.RepairToolCall = options?.RepairToolCall ?? _repairToolCall;
        run.RecordInputs = options?.ShouldRecordInputs;
        run.RecordOutputs = options?.ShouldRecordOutputs;
        ToolSchemaChecks.AssertToolsContext(run.Tools, run.ToolsContext);
    }
}
