using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The tool calls members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private enum ToolStepOutcome { Continue, Blocked, ToolFailed, Paused, HookFailed, Cancelled }

    private sealed class ToolStepResult
    {
        public ToolStepOutcome Outcome { get; set; } = ToolStepOutcome.Continue;
    }

    /// <summary>
    /// Runs the tool calls of one model turn. Reports whether the run was blocked, paused for
    /// approval, or can continue.
    /// </summary>
    private async IAsyncEnumerable<RunUpdate> RunToolCallsAsync(
        RunState run,
        ModelTurn turn,
        ToolStepResult result,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // calls the framework already ran are recorded first, so the next model call sees
        // them, and never run again.
        foreach (var done in turn.ExecutedToolCalls ?? [])
        {
            var doneId = string.IsNullOrEmpty(done.Call.Id) ? _newId() : done.Call.Id;
            run.OpenStep?.ToolCallIds.Add(doneId);
            yield return EmitUpdate(run, RunUpdateEventKinds.ToolCall, new
            {
                toolCallId = doneId,
                toolName = done.Call.Name,
                input = ParseInput(done.Call.InputJson) ?? ParseInput("{}")!.Value,
            });
            run.RecordSpan(new RunSpan(RunSpanKind.Tool, run.Spans.Count, done.IsFailed ? RunSpanState.Error : RunSpanState.Ok, done.Call.Name,
                Attributes: new Dictionary<string, string>(StringComparer.Ordinal) { ["sf.ai.tool.executed_by"] = "framework" }));
            // 98-A: the output is untrusted data like any tool result, so it can be sanitised,
            // taint the run or block it.
            var doneText = done.Output;
            var doneGuardrails = run.Guardrails ?? _guardrails;
            if (doneGuardrails is not null && doneText.Length > 0)
            {
                var inspected = await InspectWithSpanAsync(run, "untrusted", () => doneGuardrails.InspectUntrustedDataAsync($"tool:{done.Call.Name}", doneText, cancellationToken)).ConfigureAwait(false);
                doneText = inspected.ProcessedContent;
                Absorb(run, inspected);
                if (inspected.Findings.Count > 0)
                    await EmitAuditAsync(run, ComplianceAuditEventKinds.GuardrailTriggered, new { findings = inspected.Findings }, toolName: done.Call.Name, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            run.AddToolMessage(new RunMessage(RunMessageKind.Tool, doneText, ToolCallId: doneId, ToolName: done.Call.Name, IsFailed: done.IsFailed, ToolInputJson: done.Call.InputJson));
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            await EmitAuditAsync(run, ComplianceAuditEventKinds.ToolExecuted, new { toolCallId = doneId, result = doneText, executedBy = "framework" }, toolName: done.Call.Name, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (run.Blocked)
            {
                result.Outcome = ToolStepOutcome.Blocked;
                yield break;
            }
        }

        run.ToolStep = new ToolStepInfo(
            run.Messages.Count,
            null,
            run.Messages.Count > 0 && run.Messages[^1].Role == RunMessageKind.Assistant);
        // R8.5: the status of every call is settled, in call order, before the first handler runs.
        var plans = new List<ToolCallPlan>();
        foreach (var original in turn.ToolCalls ?? [])
        {
            var toolCallId = string.IsNullOrEmpty(original.Id) ? _newId() : original.Id;
            var call = original with { Id = toolCallId };
            var (tool, invalidText) = CheckToolCall(run, call);
            var isRepairFailed = false;
            if (run.RepairToolCall is { } repair && (tool is null || invalidText is not null))
            {
                // R9.7: one repair attempt per call. Anything but a valid repair keeps the failed
                // result.
                var failure = tool is null
                    ? new AIException($"Tool '{call.Name}' is not registered.", AIErrorCodes.ToolNotFound)
                    : new AIException(invalidText!, AIErrorCodes.ToolInputInvalid);
                try
                {
                    var fixedCall = await repair(new RepairToolCallContext(
                        new CallbackToolCall(toolCallId, call.Name, ParseInput(call.InputJson) ?? ParseInput("{}")!.Value), failure,
                        run.Tools.Where(item => run.Visible.Contains(item.Key)).ToDictionary(item => item.Key, item => item.Value.Declaration, StringComparer.Ordinal),
                        HistorySnapshot(run))).ConfigureAwait(false);
                    if (fixedCall is not null)
                    {
                        var next = new ToolCall(toolCallId, fixedCall.ToolName, fixedCall.Input.GetRawText());
                        var again = CheckToolCall(run, next);
                        if (again.Tool is not null && again.InvalidText is null)
                        {
                            call = next;
                            (tool, invalidText) = again;
                        }
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    isRepairFailed = true;
                }
            }
            if (tool is null || invalidText is not null)
            {
                plans.Add(new ToolCallPlan(call, toolCallId, tool, invalidText, null, isRepairFailed));
                continue;
            }
            var approval = await ResolveApprovalAsync(run, tool.Value.Declaration, toolCallId, ParseInput(call.InputJson) ?? ParseInput("{}")!.Value).ConfigureAwait(false);
            if (approval is null)
            {
                result.Outcome = ToolStepOutcome.HookFailed;
                yield break;
            }
            plans.Add(new ToolCallPlan(call, toolCallId, tool, null, approval, isRepairFailed));
        }

        // R9.5: with a limit above 1, the handlers that may run start now, up to that many at once;
        // results are still recorded in call order.
        var started = new Dictionary<ToolCallPlan, Task<ToolHandlerOutcome>>(ReferenceEqualityComparer.Instance);
        using var slots = run.ToolCallConcurrency > 1 ? new SemaphoreSlim(Math.Min(run.ToolCallConcurrency, Math.Max(1, plans.Count))) : null;
        if (slots is not null && !(_authorization is not null && _identity is not null))
        {
            foreach (var plan in plans)
            {
                if (plan.Tool is not { } startTool || plan.Approval is not { } startApproval) continue;
                if (startApproval.IsGated || startApproval.Status is ToolApprovalKind.Denied or ToolApprovalKind.UserApproval || run.Tainted) continue;
                if (LowConfidenceGate(run, startTool.Declaration, ParseInput(plan.Call.InputJson)) is not null) continue;
                if (HasStaleBaseState(startTool.Declaration)) continue;
                started[plan] = InvokeHandlerLimitedAsync(run, startTool, plan.ToolCallId, plan.Call.InputJson, slots, cancellationToken);
            }
        }

        foreach (var plan in plans)
        {
            var (call, toolCallId, plannedTool, invalidText, approval, _) = plan;
            var parsedInput = ParseInput(call.InputJson) ?? ParseInput("{}")!.Value;
            run.OpenStep?.ToolCallIds.Add(toolCallId);
            yield return EmitUpdate(run, RunUpdateEventKinds.ToolCall, new
            {
                toolCallId,
                toolName = call.Name,
                input = parsedInput,
            });
            if (plannedTool is not { } tool)
            {
                run.AddSpan(RunSpanKind.Tool, RunSpanState.Error, call.Name);
                WarnRepairFailed(run, plan);
                run.AddToolMessage(new RunMessage(RunMessageKind.Tool, "unregistered tool", ToolCallId: toolCallId, ToolName: call.Name, IsFailed: true, ToolInputJson: call.InputJson), error: (AIErrorCodes.ToolNotFound, $"Tool '{call.Name}' is not registered."));
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
                continue;
            }
            if (invalidText is not null || approval is null)
            {
                RecordInvalidInput(run, tool.Declaration, toolCallId, call.InputJson, invalidText ?? "");
                WarnRepairFailed(run, plan);
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
                continue;
            }
            if (started.TryGetValue(plan, out var running))
            {
                await ExecuteAsync(run, tool, toolCallId, call.InputJson, cancellationToken, started: running).ConfigureAwait(false);
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
                if (cancellationToken.IsCancellationRequested && !run.HandlerFailed)
                {
                    result.Outcome = ToolStepOutcome.Cancelled;
                    yield break;
                }
                if (run.Blocked || run.HandlerFailed) break;
                continue;
            }
            // A step's earlier handlers may have tainted the run or raised or lifted a
            // low-confidence document: the gates are read again here.
            var lowConfidence = LowConfidenceGate(run, tool.Declaration, parsedInput);
            var settled = approval;
            if (settled.IsGated && !run.Tainted && lowConfidence is null)
            {
                var again = await ResolveApprovalAsync(run, tool.Declaration, toolCallId, parsedInput).ConfigureAwait(false);
                if (again is null)
                {
                    result.Outcome = ToolStepOutcome.HookFailed;
                    yield break;
                }
                settled = again;
            }
            if (settled.Status == ToolApprovalKind.Denied)
            {
                DenyToolCall(run, tool.Declaration.Name, toolCallId, call.InputJson, settled.Reason);
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
                continue;
            }
            if (settled.Status == ToolApprovalKind.UserApproval || run.Tainted || lowConfidence is not null)
            {
                run.AddSpan(RunSpanKind.Approval, RunSpanState.Ok, tool.Declaration.Name);
                QueueApproval(run, tool.Declaration, toolCallId, parsedInput, call.InputJson, lowConfidence, settled.Status == ToolApprovalKind.UserApproval ? settled : null);
                await EmitAuditAsync(run, ComplianceAuditEventKinds.ApprovalRequested, new { toolCallId, input = call.InputJson }, toolName: tool.Declaration.Name, cancellationToken: cancellationToken).ConfigureAwait(false);
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
                continue;
            }
            await ExecuteAsync(run, tool, toolCallId, call.InputJson, cancellationToken).ConfigureAwait(false);
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            if (cancellationToken.IsCancellationRequested && !run.HandlerFailed)
            {
                result.Outcome = ToolStepOutcome.Cancelled;
                yield break;
            }
            if (run.Blocked || run.HandlerFailed) break;
        }

        result.Outcome = run.Blocked ? ToolStepOutcome.Blocked : run.HandlerFailed ? ToolStepOutcome.ToolFailed : run.Pending.Count > 0 ? ToolStepOutcome.Paused : ToolStepOutcome.Continue;
    }

    /// <summary>
    /// Runs the tool calls of a model turn, then keeps asking the model while it answers with more
    /// tool calls and no text.
    /// Stops when a tool is blocked, a call needs approval, the model fails, or the turn has text;
    /// then finishes the run.
    /// Shared by <see cref="RunStreamingAsync"/> and <see cref="ResumeStreamingAsync"/>.
    /// </summary>
    private async IAsyncEnumerable<RunUpdate> DriveToolLoopAsync(
        RunState run,
        ModelTurn turn,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (true)
        {
            // R15: text next to tool calls is the step's assistant message; the loop goes on after
            // the tools.
            if (turn.ToolCalls is { Count: > 0 })
            {
                var stepText = !string.IsNullOrEmpty(turn.Text) ? turn.Text : run.Streamed ? run.StreamedText : "";
                if (!string.IsNullOrEmpty(stepText))
                    run.Messages.Add(new RunMessage(RunMessageKind.Assistant, stepText));
                run.StreamedText = "";
            }
            // RG-04 D1: a call that leads to another call gets its own model span, before the tool
            // spans it causes.
            if (turn.ToolCalls is { Count: > 0 })
                run.RecordSpan(ModelSpan(run, RunSpanState.Ok, turn, turn.TokenCounts, null));
            var step = new ToolStepResult();
            await foreach (var u in RunToolCallsAsync(run, turn, step, cancellationToken).ConfigureAwait(false))
                yield return u;
            if (step.Outcome == ToolStepOutcome.Blocked)
            {
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run) });
                yield break;
            }
            if (step.Outcome == ToolStepOutcome.HookFailed)
            {
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, RunFailureKind.ModelError) });
                yield break;
            }
            if (step.Outcome == ToolStepOutcome.Cancelled)
            {
                foreach (var u in CancelStreaming(run))
                    yield return u;
                yield break;
            }
            if (step.Outcome == ToolStepOutcome.ToolFailed)
            {
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, ToolFailureReason(run)) });
                yield break;
            }
            if (step.Outcome == ToolStepOutcome.Paused)
            {
                KeepPaused(run);
                yield return EmitUpdate(run, RunUpdateEventKinds.RunPaused, new { record = run.ToRecord(RunStatus.Running) });
                yield break;
            }
            if (!(turn.ToolCalls is { Count: > 0 }))
                break;

            foreach (var u in FinishStep(run))
                yield return u;
            await NotifyStepsAsync(run.Id, () => run.ToRecord(RunStatus.Running), cancellationToken).ConfigureAwait(false);
            var stoppedByCondition = false;
            await foreach (var u in StopIfRequestedAsync(run, cancellationToken).ConfigureAwait(false))
            {
                stoppedByCondition = true;
                yield return u;
            }
            if (stoppedByCondition)
                yield break;
            await DrainSteersAsync(run, cancellationToken).ConfigureAwait(false);
            if (!EnsureModelForFollowUpCall(run))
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
            var outcomeBox = new TurnOutcomeBox();
            await foreach (var live in ExecuteModelTurnLiveAsync(run, outcomeBox, cancellationToken).ConfigureAwait(false))
                yield return live;
            var outcome = outcomeBox.Outcome;
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            if (outcome.Cancelled)
            {
                foreach (var u in CancelStreaming(run))
                    yield return u;
                yield break;
            }
            if (outcome.FailedReason is { } failReason)
            {
                run.AddModelErrorSpan();
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
                RecordStreamedPartial(run);
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, failReason) });
                yield break;
            }
            turn = outcome.Turn;
            run.TokenCounts = turn.TokenCounts ?? run.TokenCounts;
        }

        await foreach (var u in FinishStreamingAsync(run, turn, cancellationToken).ConfigureAwait(false))
            yield return u;
    }

    /// <summary>
    /// One tool call of a step, settled before any handler runs: no tool, an invalid input, or an
    /// approval status.
    /// </summary>
    private sealed record ToolCallPlan(ToolCall Call, string ToolCallId, (ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler)? Tool, string? InvalidText, ApprovalResolution? Approval, bool IsRepairFailed = false);
}
