using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The callbacks members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private sealed class CallbackState
    {
        public Dictionary<string, string> Inputs { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, string> Values { get; } = new(StringComparer.Ordinal);
        public int Notified { get; set; }
    }

    /// <summary>
    /// Calls one callback and awaits it. A throw goes to <c>OnError</c>; a throw from
    /// <c>OnError</c> is dropped (RG-07 D3). The runner's callback fires first.
    /// </summary>
    /// <remarks>
    /// A throw also adds the run warning <c>callback_failed</c> when <paramref name="run"/> is
    /// still in flight; the run's status never changes.
    /// </remarks>
    private async ValueTask InvokeCallbackAsync(UpdateHandler? perRun, Func<UpdateHandler, Func<CancellationToken, ValueTask>?> pick, CancellationToken ct, bool isError = false, RunState? run = null)
    {
        foreach (var source in new[] { _callbacks, perRun })
        {
            if (source is null || pick(source) is not { } call) continue;
            try
            {
                await call(ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                if (isError) continue;
                if (run is not null) run.Attributes["sf.ai.warning"] = SpanWarnings.Append(run.Attributes.GetValueOrDefault("sf.ai.warning"), "callback_failed");
                await InvokeCallbackAsync(perRun, c => c.OnError is { } h ? t => h(new RunErrorEvent(null, null, ex), t) : null, ct, isError: true).ConfigureAwait(false);
            }
        }
    }

    private async Task NotifyStepsAsync(string runId, Func<RunRecord> record, CancellationToken ct, UpdateHandler? perRun = null)
    {
        if (!_callbackStates.TryGetValue(runId, out var state)) return;
        _liveRuns.TryGetValue(runId, out var run);
        var steps = RunSteps.From(record(), state.Inputs, state.Values, _capture.Value?.Responses, _capture.Value is { ShouldIncludeRawUsage: true } c ? c.RawUsages : null);
        while (state.Notified < steps.Count)
        {
            var step = steps[state.Notified++];
            await InvokeCallbackAsync(perRun ?? run?.PerRunCallbacks, c => c.OnStepEnd is { } h ? t => h(step, t) : null, ct, run: run).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The runs that have callbacks, by run id, so the tool and step callbacks can reach their run.
    /// </summary>
    private readonly ConcurrentDictionary<string, RunState> _liveRuns = new(StringComparer.Ordinal);

    private bool HasCallbacks(UpdateHandler? perRun) => _callbacks is not null || perRun is not null;

    private CallbackModel CallbackModelOf(RunState run) => new(ProviderOf(run), ModelIdOf(run));

    /// <summary>
    /// The provider recorded for a call: the model <c>PrepareStep</c> chose, else the routed one,
    /// else the runner's default.
    /// </summary>
    private string? ProviderOf(RunState run) => run.StepOverride?.Provider?.Name ?? run.Route?.ProviderId ?? _defaultProvider;

    /// <summary>
    /// The model id recorded for a call: the model <c>PrepareStep</c> chose, else the routed one,
    /// else the runner's default.
    /// </summary>
    private string? ModelIdOf(RunState run) => run.StepOverride?.Provider?.ModelId ?? run.Route?.ModelId ?? _defaultModelId;

    /// <summary>
    /// The messages a callback sees: a copy without the runner's private fields.
    /// </summary>
    private static IReadOnlyList<RunMessage> CallbackMessages(RunState run) =>
        EffectiveModelMessages(run).Select(m => m with { ToolInputJson = null }).ToList().AsReadOnly();

    /// <summary>
    /// RG-07: fires the callbacks around a stream of updates. Without callbacks the stream passes
    /// through.
    /// </summary>
    private async IAsyncEnumerable<RunUpdate> WithCallbacksAsync(
        IAsyncEnumerable<RunUpdate> source, UpdateHandler? perRun, string? resumedRunId, [EnumeratorCancellation] CancellationToken ct, OutputSchema? runOutput = null, bool exposeSteps = false)
    {
        var effectiveOutput = runOutput ?? _output;
        if (_callbacks is null && perRun is null)
        {
            await foreach (var passed in source.WithCancellation(ct).ConfigureAwait(false)) yield return passed;
            yield break;
        }
        var capture = _capture.Value ?? new TurnCapture(_includeRawUsage);
        _capture.Value = capture;
        string? runId = resumedRunId;
        var ended = false;
        await using var enumerator = source.GetAsyncEnumerator(ct);
        while (true)
        {
            RunUpdate update;
            try
            {
                if (!await enumerator.MoveNextAsync().ConfigureAwait(false)) break;
                update = enumerator.Current;
            }
            catch (Exception ex)
            {
                await InvokeCallbackAsync(perRun, c => c.OnError is { } h ? t => h(new RunErrorEvent(null, null, ex), t) : null, CancellationToken.None, isError: true).ConfigureAwait(false);
                throw;
            }
            runId = update.RunId;
            if (!_callbackStates.TryGetValue(runId, out var state))
            {
                state = new CallbackState();
                if (resumedRunId is not null && _paused.TryGetValue(runId, out var pausedRun))
                    state.Notified = RunSteps.From(pausedRun.ToRecord(RunStatus.Running), null).Count;
                _callbackStates[runId] = state;
            }
            if (update.EventKind == RunUpdateEventKinds.ToolCall
                && update.Payload.TryGetProperty("toolCallId", out var id) && id.ValueKind == JsonValueKind.String
                && update.Payload.TryGetProperty("input", out var input) && input.ValueKind == JsonValueKind.Object)
                state.Inputs[id.GetString()!] = input.GetRawText();
            if (update.EventKind == RunUpdateEventKinds.ToolResult
                && update.Payload.TryGetProperty("toolCallId", out var resultId) && resultId.ValueKind == JsonValueKind.String
                && update.Payload.TryGetProperty("value", out var resultValue) && resultValue.ValueKind != JsonValueKind.Null)
                state.Values[resultId.GetString()!] = resultValue.GetRawText();
            _liveRuns.TryGetValue(runId, out var liveRun);
            if (liveRun is not null && update.EventKind == RunUpdateEventKinds.RunStarted)
            {
                var start = new RunStartEvent(runId, CallbackModelOf(liveRun), liveRun.CallSettings, liveRun.RuntimeContext);
                await InvokeCallbackAsync(perRun, c => c.OnStart is { } h ? t => h(start, t) : null, ct, run: liveRun).ConfigureAwait(false);
            }
            else if (liveRun is not null && update.EventKind == RunUpdateEventKinds.StepStarted)
            {
                var stepStart = new StepStartEvent(update.Payload.GetProperty("stepIndex").GetInt32(), CallbackModelOf(liveRun), CallbackMessages(liveRun), liveRun.RuntimeContext);
                await InvokeCallbackAsync(perRun, c => c.OnStepStart is { } h ? t => h(stepStart, t) : null, ct, run: liveRun).ConfigureAwait(false);
            }
            var isHidden = !exposeSteps && update.EventKind is RunUpdateEventKinds.StepStarted or RunUpdateEventKinds.StepFinished
                or RunUpdateEventKinds.ToolInputStart or RunUpdateEventKinds.ToolInputDelta or RunUpdateEventKinds.ToolInputEnd;
            if (!isHidden) await InvokeCallbackAsync(perRun, c => c.OnChunk is { } h ? t => h(update, t) : null, ct, run: liveRun).ConfigureAwait(false);
            if (!isHidden) yield return update;
            if (update.EventKind is RunUpdateEventKinds.RunCompleted or RunUpdateEventKinds.RunFailed or RunUpdateEventKinds.RunCancelled or RunUpdateEventKinds.RunPaused)
            {
                var record = JsonSerializer.Deserialize<RunRecord>(update.Payload.GetProperty("record").GetRawText(), JsonWireFormat.Options)!;
                if (update.EventKind is RunUpdateEventKinds.RunCompleted or RunUpdateEventKinds.RunPaused)
                    await NotifyStepsAsync(runId, () => record, ct, perRun).ConfigureAwait(false);
                if (update.EventKind == RunUpdateEventKinds.RunCompleted)
                {
                    var result = RunResult.From(record, new RunResultOptions
                    {
                        ToolInputsJson = state.Inputs,
                        HasOutputSchema = effectiveOutput is { Kind: not OutputKind.Text },
                        ProviderMetadata = capture.Metadata,
                        ToolValuesJson = state.Values,
                        OutputKey = effectiveOutput?.UnwrapKey,
                        Responses = capture.Responses,
                        RawUsages = capture.ShouldIncludeRawUsage ? capture.RawUsages : null,
                    });
                    await InvokeCallbackAsync(perRun, c => c.OnEnd is { } h ? t => h(result, t) : null, ct).ConfigureAwait(false);
                }
                else if (update.EventKind == RunUpdateEventKinds.RunFailed)
                {
                    await InvokeCallbackAsync(perRun, c => c.OnError is { } h ? t => h(new RunErrorEvent(record, record.FailureReason, null), t) : null, ct, isError: true).ConfigureAwait(false);
                }
                if (update.EventKind != RunUpdateEventKinds.RunPaused)
                {
                    _callbackStates.TryRemove(runId, out _);
                    _liveRuns.TryRemove(runId, out _);
                    ended = true;
                }
            }
        }
        if (!ended && runId is not null && !_paused.ContainsKey(runId))
        {
            _callbackStates.TryRemove(runId, out _);
            _liveRuns.TryRemove(runId, out _);
        }
    }

    private async Task<RunResult> CollectResultAsync(IAsyncEnumerable<RunUpdate> updates, CancellationToken cancellationToken, OutputSchema? runOutput = null, bool? includeRawUsage = null)
    {
        var effectiveOutput = runOutput ?? _output;
        var thrown = new System.Runtime.CompilerServices.StrongBox<System.Runtime.ExceptionServices.ExceptionDispatchInfo?>();
        _thrownSink.Value = thrown;
        var capture = new TurnCapture(includeRawUsage ?? _includeRawUsage);
        _capture.Value = capture;
        var collector = new RunResultCollector(effectiveOutput is { Kind: not OutputKind.Text }, capture, effectiveOutput?.UnwrapKey, effectiveOutput);
        await foreach (var update in updates.ConfigureAwait(false)) collector.Observe(update);
        return RunSettler.Settle(collector.Result(), thrown.Value, cancellationToken);
    }
}
