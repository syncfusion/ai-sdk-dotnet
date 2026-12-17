using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The loop members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// The schema of a structured streaming run.
    /// </summary>
    private sealed record StructuredRun(string SchemaJson, JsonElement Schema);

    private async IAsyncEnumerable<RunUpdate> StreamRunAsync(
        string input,
        string? runId,
        string? threadId,
        string? scope,
        [EnumeratorCancellation] CancellationToken cancellationToken,
        IReadOnlyList<RunMessage>? messages,
        bool ephemeral,
        string? instructions,
        StructuredRun? structured = null,
        ModelCallSettings? callSettings = null,
        bool? stepEvents = null,
        IReadOnlyList<RunnerTool>? runTools = null,
        IReadOnlyList<StopCondition>? stopWhen = null,
        OutputSchema? output = null,
        RunTimeouts? timeout = null,
        UpdateHandler? callbacks = null,
        RunOptions? runOptions = null)
    {
        var effectiveHistory = messages;
        // An ephemeral run neither reads nor writes the conversation store.
        if (effectiveHistory is null && !ephemeral && !string.IsNullOrWhiteSpace(threadId) && (ThreadStore is not null || OpsStore is not null))
        {
            var loaded = await LoadThreadHistoryFromStoreAsync(threadId!, scope, cancellationToken).ConfigureAwait(false);
            if (loaded.Count > 0)
                effectiveHistory = loaded;
        }

        var run = new RunState(runId ?? _newId(), JsonWireFormat.FormatTimestamp(_timeProvider.GetUtcNow()), threadId, scope,
            _runnerIdentity, _lastSequenceNumber, _outcome,
            _guardrails?.CreateRunScope(_identity));
        if (_spanTiming) run.StartTiming(_clockMs);
        BindTelemetry(run);
        run.Ephemeral = ephemeral;
        run.Instructions = instructions;
        run.Structured = structured;
        run.CallSettings = CallSettingsRules.ResolveCallSettings(_defaultCallSettings, callSettings);
        run.ShouldEmitStepEvents = stepEvents ?? _stepEvents;
        if (HasCallbacks(callbacks))
        {
            run.ShouldEmitStepEvents = true;
            run.PerRunCallbacks = callbacks;
            _liveRuns[run.Id] = run;
        }
        run.StopWhen = stopWhen;
        run.Output = output ?? _output;
        run.ToolErrorPolicy = _toolErrorPolicy ?? Core.ToolErrorPolicy.FeedBack;
        run.Timeout = RunTimeouts.Merge(_timeout, timeout?.Validated());
        run.StartTimestamp = _timeProvider.GetTimestamp();
        BindRunTools(run, runTools);
        BindRunOptions(run, runOptions);
        if (run.CallSettings?.ToolChoice is { Kind: ToolChoiceKind.Tool or ToolChoiceKind.Required } requested)
        {
            await DeclarationsAsync(run, cancellationToken).ConfigureAwait(false);
            CallSettingsRules.ValidateToolChoice(requested, run.Visible);
        }

        if (effectiveHistory is { Count: > 0 })
        {
            foreach (var msg in effectiveHistory)
                run.Messages.Add(msg);
            if (!string.IsNullOrEmpty(input))
            {
                var last = run.Messages[^1];
                if (last.Role != RunMessageKind.User || !string.Equals(last.Text, input, StringComparison.Ordinal))
                    run.Messages.Add(new RunMessage(RunMessageKind.User, input));
            }
        }
        else
        {
            run.Messages.Add(new RunMessage(RunMessageKind.User, input));
        }

        run.PromptIndex = ThreadTranscript.FindLastUserIndex(run.Messages);
        var latestPrompt = run.Messages[run.PromptIndex].Text ?? input ?? "";

        yield return EmitUpdate(run, RunUpdateEventKinds.RunStarted, new
        {
            startedAt = run.StartedAt,
            runner = run.Runner,
            threadId = run.ThreadId,
        });
        await EmitAuditAsync(run, ComplianceAuditEventKinds.PromptSubmitted, new { prompt = latestPrompt }, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (cancellationToken.IsCancellationRequested)
        {
            foreach (var u in CancelStreaming(run))
                yield return u;
            yield break;
        }

        var inputLength = (run.Messages[run.PromptIndex].Text ?? "").Length;
        if (_maxInputCharacters is { } maxInput && inputLength > maxInput)
        {
            run.RecordSpan(new RunSpan(RunSpanKind.Guardrail, run.Spans.Count, RunSpanState.Error, Attributes: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["sf.ai.error.code"] = AIErrorCodes.RunnerInputTooLong,
                ["sf.ai.error.message"] = $"The input has {inputLength} characters; the limit is {maxInput}.",
            }));
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            run.RunError = new RunError(AIErrorCodes.RunnerInputTooLong, $"The input has {inputLength} characters; the limit is {maxInput}.");
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run) });
            yield break;
        }

        if (!await InspectInputAsync(run, cancellationToken).ConfigureAwait(false))
        {
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run) });
            yield break;
        }
        foreach (var u in FlushPendingUpdates(run))
            yield return u;

        if (!await PrepareInstructionsAsync(run, cancellationToken).ConfigureAwait(false))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                foreach (var u in CancelStreaming(run))
                    yield return u;
                yield break;
            }
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, run.FailureReason) });
            yield break;
        }

        if (!await PrepareModelCallAsync(run, cancellationToken).ConfigureAwait(false))
        {
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, run.FailureReason) });
            yield break;
        }
        foreach (var u in FlushPendingUpdates(run))
            yield return u;

        if (!await PrepareStepAsync(run, cancellationToken).ConfigureAwait(false))
        {
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, RunFailureKind.ModelError) });
            yield break;
        }
        foreach (var u in StartStep(run))
            yield return u;
        var initialOutcomeBox = new TurnOutcomeBox();

        await foreach (var live in ExecuteModelTurnLiveAsync(run, initialOutcomeBox, cancellationToken).ConfigureAwait(false))
            yield return live;

        var initialOutcome = initialOutcomeBox.Outcome;
        foreach (var u in FlushPendingUpdates(run))
            yield return u;

        if (initialOutcome.Cancelled)
        {
            foreach (var u in CancelStreaming(run))
                yield return u;
            yield break;
        }
        if (initialOutcome.FailedReason is { } failReason)
        {
            run.AddModelErrorSpan();
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            RecordStreamedPartial(run);
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, failReason) });
            yield break;
        }

        var turn = initialOutcome.Turn;
        run.TokenCounts = turn.TokenCounts ?? run.TokenCounts;
        await foreach (var u in DriveToolLoopAsync(run, turn, cancellationToken).ConfigureAwait(false))
            yield return u;
    }
}
