using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The finish members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private async IAsyncEnumerable<RunUpdate> FinishStreamingAsync(
        RunState run,
        ModelTurn turn,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _paused.TryRemove(run.Id, out _);
        var cancelled = cancellationToken.IsCancellationRequested;
        var verificationFailed = run.Spans.Any(s => s.Kind == RunSpanKind.Verification && s.State == RunSpanState.Error);
        var spanAttrs = _modelSpanAttributes is { Count: > 0 }
            ? new Dictionary<string, string>(_modelSpanAttributes, StringComparer.Ordinal)
            : null;

        var outputSchemaJson = run.OutputSchemaJson;
        var outputSchema = run.Structured?.Schema ?? (ReferenceEquals(run.Output, _output) ? _outputSchema : null);
        var isJsonOutput = run.IsJsonOutput;
        var strictOutput = run.Output?.IsStrict == true;
        bool AnswerOk(string text) => isJsonOutput ? AnswerSchemaCheck.IsJsonText(text) : AnswerSchemaCheck.MatchesSchema(text, outputSchemaJson!, outputSchema, strictOutput);
        if (IsLiveStructured(run) && !cancelled && StructuredStream.IsTruncated(turn.Text ?? run.StreamedText))
        {
            // A stream that ended before the root object closed gets no repair turn
            // (structured-streaming fixtures).
            run.RecordSpan(ModelSpan(run, RunSpanState.Error, turn, run.TokenCounts, spanAttrs));
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            run.TerminalStatus = RunStatus.Failed;
            run.FailureReason = RunFailureKind.SchemaInvalid;
            var truncatedRecord = run.ToRecord(RunStatus.Failed, RunFailureKind.SchemaInvalid);
            await PersistCompletedRunToStoreAsync(truncatedRecord, run.Messages.Skip(run.PromptIndex).ToList(), cancellationToken).ConfigureAwait(false);
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = truncatedRecord });
            yield break;
        }

        if ((outputSchemaJson is not null || isJsonOutput) && !cancelled && !AnswerOk(turn.Text ?? ""))
        {
            run.RecordSpan(ModelSpan(run, RunSpanState.Ok, turn, run.TokenCounts, spanAttrs));
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            if (!EnsureModelForFollowUpCall(run))
            {
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, run.FailureReason) });
                yield break;
            }
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            var repairOutcomeBox = new TurnOutcomeBox();
            run.IsRepairCall = true;
            try
            {
                await foreach (var live in ExecuteModelTurnLiveAsync(run, repairOutcomeBox, cancellationToken).ConfigureAwait(false))
                    yield return live;
            }
            finally { run.IsRepairCall = false; }
            var repairOutcome = repairOutcomeBox.Outcome;
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            if (repairOutcome.Cancelled)
            {
                foreach (var u in CancelStreaming(run))
                    yield return u;
                yield break;
            }
            if (repairOutcome.FailedReason is { } repairFailReason)
            {
                run.AddModelErrorSpan();
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, repairFailReason) });
                yield break;
            }
            var repairTurn = repairOutcome.Turn;
            run.TokenCounts = repairTurn.TokenCounts ?? run.TokenCounts;
            var repairedSchemaOk = AnswerOk(repairTurn.Text ?? "");
            var repairedText = repairTurn.Text ?? "";
            var guardrailBlocked = false;
            var guardrails = run.Guardrails ?? _guardrails;
            if (guardrails is not null && !string.IsNullOrEmpty(repairedText))
            {
                var inspected = await InspectWithSpanAsync(run, "output", () => guardrails.InspectOutputAsync(repairedText, null, cancellationToken)).ConfigureAwait(false);
                RecordNotEvaluated(run, inspected);
                repairedText = inspected.ProcessedContent;
                run.Findings.AddRange(inspected.Findings);
                if (!inspected.IsAllowed)
                    guardrailBlocked = true;
            }
            run.Guardrails = null;
            var postGuardrailSchemaOk = repairedSchemaOk && AnswerOk(repairedText);
            var repairModelSpanOk = postGuardrailSchemaOk && !guardrailBlocked && !verificationFailed;
            run.RecordSpan(ModelSpan(run, repairModelSpanOk ? RunSpanState.Ok : RunSpanState.Error, repairTurn, run.TokenCounts, spanAttrs, "output_repair"));
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            if (!string.IsNullOrEmpty(repairedText) && !guardrailBlocked)
            {
                run.Messages.Add(new RunMessage(RunMessageKind.Assistant, repairedText));
                if (!run.Streamed)
                    yield return EmitUpdate(run, RunUpdateEventKinds.TextDelta, new { text = repairedText });
            }
            if (guardrailBlocked)
            {
                run.TerminalStatus = RunStatus.Failed;
                run.FailureReason = RunFailureKind.PolicyBlocked;
                var failedRecord = run.ToRecord(RunStatus.Failed, RunFailureKind.PolicyBlocked);
                await PersistCompletedRunToStoreAsync(failedRecord, run.Messages.Skip(run.PromptIndex).ToList(), cancellationToken).ConfigureAwait(false);
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = failedRecord });
            }
            else if (!postGuardrailSchemaOk)
            {
                run.TerminalStatus = RunStatus.Failed;
                run.FailureReason = RunFailureKind.SchemaInvalid;
                var failedRecord = run.ToRecord(RunStatus.Failed, RunFailureKind.SchemaInvalid);
                await PersistCompletedRunToStoreAsync(failedRecord, run.Messages.Skip(run.PromptIndex).ToList(), cancellationToken).ConfigureAwait(false);
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = failedRecord });
            }
            else if (verificationFailed)
            {
                run.TerminalStatus = RunStatus.Failed;
                run.FailureReason = RunFailureKind.VerificationFailed;
                var failedRecord = run.ToRecord(RunStatus.Failed, RunFailureKind.VerificationFailed);
                await PersistCompletedRunToStoreAsync(failedRecord, run.Messages.Skip(run.PromptIndex).ToList(), cancellationToken).ConfigureAwait(false);
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = failedRecord });
            }
            else
            {
                foreach (var u in FinishStep(run))
                    yield return u;
                await NotifyStepsAsync(run.Id, () => run.ToRecord(RunStatus.Running), cancellationToken).ConfigureAwait(false);
                run.TerminalStatus = RunStatus.Completed;
                var completedRepairRecord = run.ToRecord(RunStatus.Completed);
                if (!run.Ephemeral) await PersistCompletedRunToStoreAsync(completedRepairRecord, run.Messages.Skip(run.PromptIndex).ToList(), cancellationToken).ConfigureAwait(false);
                yield return EmitUpdate(run, RunUpdateEventKinds.RunCompleted, new { record = completedRepairRecord });
            }
            yield break;
        }

        var text = run.Streamed && run.StreamedText.Length > 0 ? run.StreamedText : turn.Text ?? "";
        run.StreamedText = "";
        var outputBlocked = false;
        if (!string.IsNullOrEmpty(text))
        {
            var guardrails = run.Guardrails ?? _guardrails;
            if (guardrails is not null)
            {
                var inspected = await InspectWithSpanAsync(run, "output", () => guardrails.InspectOutputAsync(text, null, cancellationToken)).ConfigureAwait(false);
                RecordNotEvaluated(run, inspected);
                text = inspected.ProcessedContent;
                run.Findings.AddRange(inspected.Findings);
                if (!inspected.IsAllowed)
                    outputBlocked = true;
            }
        }
        run.RecordSpan(ModelSpan(run, verificationFailed || outputBlocked ? RunSpanState.Error : cancelled ? RunSpanState.Cancelled : RunSpanState.Ok, turn, run.TokenCounts, spanAttrs));
        foreach (var u in FlushPendingUpdates(run))
            yield return u;
        if (!string.IsNullOrEmpty(text) && !outputBlocked)
        {
            run.Messages.Add(new RunMessage(
                RunMessageKind.Assistant,
                text,
                IsPartial: cancelled,
                Reasoning: turn.Reasoning,
                Citations: turn.Citations is { Count: > 0 } ? new JsonValueList<CitationSource>(turn.Citations) : null));
            if (_reasoningEvents && !string.IsNullOrEmpty(turn.Reasoning))
            {
                if (!run.ReasoningStreamedLive)
                {
                    foreach (var u in EmitReasoningBlock(run, turn.Reasoning!))
                        yield return u;
                }
                if (!run.Streamed)
                    yield return EmitUpdate(run, RunUpdateEventKinds.TextDelta, new { text });
            }
            else if (!run.Streamed)
            {
                yield return EmitUpdate(run, RunUpdateEventKinds.TextDelta, string.IsNullOrEmpty(turn.Reasoning) ? new { text } : new { text, reasoning = turn.Reasoning });
            }
            else if (!string.IsNullOrEmpty(turn.Reasoning))
            {
                yield return EmitUpdate(run, RunUpdateEventKinds.TextDelta, new { reasoning = turn.Reasoning });
            }
        }
        else if (!string.IsNullOrEmpty(turn.Reasoning) && !outputBlocked)
        {
            run.Messages.Add(new RunMessage(
                RunMessageKind.Assistant,
                null,
                IsPartial: cancelled,
                Reasoning: turn.Reasoning,
                Citations: turn.Citations is { Count: > 0 } ? new JsonValueList<CitationSource>(turn.Citations) : null));
            if (_reasoningEvents)
            {
                if (!run.ReasoningStreamedLive)
                {
                    foreach (var u in EmitReasoningBlock(run, turn.Reasoning!))
                        yield return u;
                }
            }
            else
            {
                yield return EmitUpdate(run, RunUpdateEventKinds.TextDelta, new { reasoning = turn.Reasoning });
            }
        }
        run.Guardrails = null;
        if (turn.UIDefinitions is { Count: > 0 })
        {
            ApplyUiDefinitions(run, turn.UIDefinitions);
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
        }
        if (outputBlocked)
        {
            run.TerminalStatus = RunStatus.Failed;
            run.FailureReason = RunFailureKind.PolicyBlocked;
            var failedRecord = run.ToRecord(RunStatus.Failed, RunFailureKind.PolicyBlocked);
            await PersistCompletedRunToStoreAsync(failedRecord, run.Messages.Skip(run.PromptIndex).ToList(), cancellationToken).ConfigureAwait(false);
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = failedRecord });
        }
        else if (verificationFailed)
        {
            run.TerminalStatus = RunStatus.Failed;
            run.FailureReason = RunFailureKind.VerificationFailed;
            var failedRecord = run.ToRecord(RunStatus.Failed, RunFailureKind.VerificationFailed);
            await PersistCompletedRunToStoreAsync(failedRecord, run.Messages.Skip(run.PromptIndex).ToList(), cancellationToken).ConfigureAwait(false);
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = failedRecord });
        }
        else if (cancelled)
        {
            run.TerminalStatus = RunStatus.Cancelled;
            var cancelledRecord = run.ToRecord(RunStatus.Cancelled);
            await PersistCompletedRunToStoreAsync(cancelledRecord, run.Messages.Skip(run.PromptIndex).ToList(), cancellationToken).ConfigureAwait(false);
            yield return EmitUpdate(run, RunUpdateEventKinds.RunCancelled, new { record = cancelledRecord });
        }
        else
        {
            foreach (var u in FinishStep(run))
                yield return u;
            await NotifyStepsAsync(run.Id, () => run.ToRecord(RunStatus.Running), cancellationToken).ConfigureAwait(false);
            await GenerateFollowUpSuggestionsAsync(run, text, cancellationToken).ConfigureAwait(false);
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            run.TerminalStatus = RunStatus.Completed;
            var completedRecord = run.ToRecord(RunStatus.Completed);
            if (!run.Ephemeral) await PersistCompletedRunToStoreAsync(completedRecord, run.Messages.Skip(run.PromptIndex).ToList(), cancellationToken).ConfigureAwait(false);
            yield return EmitUpdate(run, RunUpdateEventKinds.RunCompleted, new { record = completedRecord });
        }
    }

    /// <summary>
    /// Records text already streamed to the caller as a partial assistant message, then clears it.
    /// </summary>
    private static void RecordStreamedPartial(RunState run)
    {
        if (run.StreamedText.Length == 0) return;
        run.Messages.Add(new RunMessage(RunMessageKind.Assistant, run.StreamedText, IsPartial: true));
        run.StreamedText = "";
    }

    private IEnumerable<RunUpdate> CancelStreaming(RunState run)
    {
        _paused.TryRemove(run.Id, out _);
        RecordStreamedPartial(run);
        run.TerminalStatus = RunStatus.Cancelled;
        run.AddSpan(RunSpanKind.Model, RunSpanState.Cancelled);
        foreach (var u in FlushPendingUpdates(run))
            yield return u;
        yield return EmitUpdate(run, RunUpdateEventKinds.RunCancelled, new { record = run.ToRecord(RunStatus.Cancelled) });
    }
}
