using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The resume stream members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private async IAsyncEnumerable<RunUpdate> StreamResumeAsync(
        string runId,
        string toolCallId,
        bool approved,
        [EnumeratorCancellation] CancellationToken cancellationToken,
        TenantIdentityContext? approverIdentity,
        JsonElement? editedInput,
        string? denialReason,
        IReadOnlyList<ApprovalHunk>? hunks,
        ModelCallSettings? resumeSettings = null,
        IReadOnlyList<RunnerTool>? resumeTools = null,
        UpdateHandler? resumeCallbacks = null,
        RunOptions? resumeOptions = null)
    {
        CallSettingsRules.ValidateCallSettings(resumeSettings);
        _resumeLockRefCounts.AddOrUpdate(runId, 1, (_, c) => c + 1);
        var gate = _resumeLocks.GetOrAdd(runId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        // Only the call that opened steering closes it: a refused resume must not close a run that
        // is streaming.
        var steeringOpened = false;
        try
        {
            if (!_paused.TryGetValue(runId, out var run) && !_decidedRuns.TryGetValue(runId, out run))
                throw new InvalidOperationException("The run is not paused for that tool call.");
            run.ResumeTiming();
            if (HasCallbacks(resumeCallbacks))
            {
                run.ShouldEmitStepEvents = true;
                run.PerRunCallbacks = resumeCallbacks;
                _liveRuns[run.Id] = run;
            }
            // RG-09 D7: a stored required or tool choice is not applied again; a stored none stays;
            // an explicit one applies.
            var storedChoice = run.CallSettings?.ToolChoice is { Kind: ToolChoiceKind.Required or ToolChoiceKind.Tool } ? null : run.CallSettings?.ToolChoice;
            var resumeChoice = resumeSettings?.ToolChoice;
            if (resumeChoice is { Kind: ToolChoiceKind.Tool or ToolChoiceKind.Required })
            {
                await DeclarationsAsync(run, cancellationToken).ConfigureAwait(false);
                CallSettingsRules.ValidateToolChoice(resumeChoice, run.Visible);
            }
            var nextChoice = resumeChoice ?? storedChoice;
            if (resumeSettings is { Temperature: not null } or { MaxOutputTokens: not null } || nextChoice != run.CallSettings?.ToolChoice)
                run.CallSettings = (run.CallSettings ?? new ModelCallSettings()) with
                {
                    Temperature = resumeSettings?.Temperature ?? run.CallSettings?.Temperature,
                    MaxOutputTokens = resumeSettings?.MaxOutputTokens ?? run.CallSettings?.MaxOutputTokens,
                    ToolChoice = nextChoice,
                };
            run.ToolChoiceUsed = false;
            steeringOpened = OpenSteering(runId);

            var pendingIndex = run.Pending.FindIndex(item => item.Approval.ToolCallId == toolCallId);
            var existingApproval = pendingIndex < 0 ? run.Approvals.FirstOrDefault(item => item.ToolCallId == toolCallId) : null;
            if (pendingIndex < 0 && existingApproval is null)
                throw new InvalidOperationException("The run is not paused for that tool call.");

            if (pendingIndex >= 0)
            {
                UseResumedRunTools(run, resumeTools);
                // R7.12: a resume uses the stopWhen and prepareStep it is given, else the runner's;
                // the contexts are taken again.
                run.StopWhen = resumeOptions?.StopWhen;
                BindRunOptions(run, resumeOptions);
            }
            var pending = pendingIndex >= 0 ? run.Pending[pendingIndex] : default;
            var targetToolName = pendingIndex >= 0 ? pending.Approval.ToolName : existingApproval!.ToolName;
            var actor = approverIdentity ?? _identity;
            if (_identity is not null && approverIdentity is not null)
            {
                if (!string.Equals(_identity.TenantId, approverIdentity.TenantId, StringComparison.Ordinal))
                    throw new InvalidOperationException($"Cross-tenant approval actor '{approverIdentity.TenantId}' is not authorized for tenant '{_identity.TenantId}'.");
                if (!approved && !string.Equals(_identity.UserId, approverIdentity.UserId, StringComparison.Ordinal))
                {
                    var canAct = _authorization is not null
                        && await _authorization.AuthorizeApprovalAsync(targetToolName, _identity, approverIdentity, cancellationToken).ConfigureAwait(false);
                    if (!canAct)
                        throw new InvalidOperationException($"Actor '{approverIdentity.UserId}' is not authorized to deny tool '{targetToolName}'.");
                }
            }
            var effectiveApproved = approved;
            var unauthorizedActor = false;
            if (approved && _authorization is not null && _identity is not null && actor is not null)
            {
                var allowedActor = await _authorization.AuthorizeApprovalAsync(targetToolName, _identity, actor, cancellationToken).ConfigureAwait(false);
                if (!allowedActor)
                {
                    if (existingApproval is not null)
                        throw new InvalidOperationException($"Approver '{actor.UserId}' is not authorized to approve tool '{targetToolName}'.");
                    effectiveApproved = false;
                    unauthorizedActor = true;
                }
            }

            if (existingApproval is not null)
            {
                var expectedResult = approved ? ApprovalResultKind.Approved : ApprovalResultKind.Denied;
                if (existingApproval.Result != expectedResult)
                    throw new InvalidOperationException($"Approval decision for tool call '{toolCallId}' was already recorded as '{existingApproval.Result}'.");

                var terminalKind = run.TerminalStatus switch
                {
                    RunStatus.Failed => RunUpdateEventKinds.RunFailed,
                    RunStatus.Cancelled => RunUpdateEventKinds.RunCancelled,
                    _ when run.Pending.Count > 0 => RunUpdateEventKinds.RunPaused,
                    _ => RunUpdateEventKinds.RunCompleted,
                };
                var snapshotStatus = run.Pending.Count > 0 ? RunStatus.Running : run.TerminalStatus;
                using var doc = JsonDocument.Parse(JsonSerializer.Serialize(new { record = run.ToRecord(snapshotStatus, run.FailureReason) }, JsonWireFormat.Options));
                yield return new RunUpdate(
                    run.Id,
                    run.SequenceNumber,
                    terminalKind,
                    doc.RootElement.Clone(),
                    JsonWireFormat.FormatTimestamp(_timeProvider.GetUtcNow()));
                yield break;
            }

            if (run.PausedExpiresAt is { } expiresAt && expiresAt < _timeProvider.GetUtcNow())
            {
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, RunFailureKind.Timeout) });
                yield break;
            }

            run.Pending.RemoveAt(pendingIndex);
            var approvalEvent = new ApprovalEvent(
                toolCallId,
                pending.Approval.ToolName,
                effectiveApproved ? ApprovalResultKind.Approved : ApprovalResultKind.Denied,
                pending.Approval.ExpectedBaseStateHash,
                editedInput,
                denialReason,
                hunks is { Count: > 0 } ? new JsonValueList<ApprovalHunk>(hunks) : null,
                pending.Approval.ToolReversibility,
                pending.Approval.CompensatingToolName,
                pending.Approval.Reason,
                pending.Approval.Confidence,
                pending.Approval.DocumentId);
            run.Approvals.Add(approvalEvent);
            _decidedRuns[run.Id] = run;
            _decidedRunOrder.Enqueue(run.Id);
            while (_decidedRuns.Count > MaxRetainedDecidedRuns && _decidedRunOrder.TryDequeue(out var oldestRunId))
            {
                _decidedRuns.TryRemove(oldestRunId, out _);
            }
            _telemetry?.ApprovalDecided(run.Id, toolCallId, approvalEvent.Result == ApprovalResultKind.Approved ? "approved" : "denied");
            yield return EmitUpdate(run, RunUpdateEventKinds.ApprovalDecided, approvalEvent);
            await EmitAuditAsync(run, ComplianceAuditEventKinds.ApprovalDecided, new { toolCallId, approved = effectiveApproved }, toolName: pending.Approval.ToolName, approvalActorId: actor?.UserId, approved: effectiveApproved, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (unauthorizedActor)
            {
                await EmitAuditAsync(run, ComplianceAuditEventKinds.ToolAuthorizationDenied, new { toolCallId, reason = "approval_actor_unauthorized", actorId = actor?.UserId }, toolName: pending.Approval.ToolName, approvalActorId: actor?.UserId, approved: false, cancellationToken: cancellationToken).ConfigureAwait(false);
                run.AddSpan(RunSpanKind.Tool, RunSpanState.Error, pending.Approval.ToolName);
                run.AddToolMessage(new RunMessage(RunMessageKind.Tool, $"Approver '{actor?.UserId}' is not authorized to approve tool '{pending.Approval.ToolName}'.", ToolCallId: toolCallId, ToolName: pending.Approval.ToolName, IsFailed: true));
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
            }
            else if (!effectiveApproved && run.Tools.TryGetValue(pending.Approval.ToolName, out var deniedTool))
            {
                if (deniedTool.Declaration.OnDenied is { } onDenied)
                {
                    try { await onDenied(pending.InputJson, cancellationToken).ConfigureAwait(false); }
                    catch (Exception ex) when (ex is not OperationCanceledException) { /* a failed remote cancel must not break the local run */ }
                }
                // R8.10: a denial with a reason is told to the model at once. Without one, the
                // message is added only when the run goes on (below).
                if (!string.IsNullOrEmpty(denialReason))
                {
                    DenyToolCall(run, pending.Approval.ToolName, toolCallId, pending.InputJson, denialReason);
                    foreach (var u in FlushPendingUpdates(run))
                        yield return u;
                }
            }
            else if (effectiveApproved)
            {
                var effectiveInputJson = editedInput.HasValue ? editedInput.Value.GetRawText() : pending.InputJson;
                var approvedTool = run.Tools[pending.Approval.ToolName];
                if (!RejectInvalidInput(run, approvedTool.Declaration, toolCallId, effectiveInputJson))
                    await ExecuteAsync(run, approvedTool, toolCallId, effectiveInputJson, cancellationToken, fromApproval: true).ConfigureAwait(false);
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
                if (cancellationToken.IsCancellationRequested && !run.HandlerFailed)
                {
                    foreach (var u in CancelStreaming(run))
                        yield return u;
                    yield break;
                }
            }

            if (run.Blocked)
            {
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run) });
                yield break;
            }

            if (run.HandlerFailed && !run.DirectToolAction)
            {
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, ToolFailureReason(run)) });
                yield break;
            }

            if (run.Pending.Count > 0)
            {
                yield return EmitUpdate(run, RunUpdateEventKinds.RunPaused, new { record = run.ToRecord(RunStatus.Running) });
                yield break;
            }

            if (run.Approvals.All(approval => approval.Result == ApprovalResultKind.Denied))
            {
                foreach (var u in FinishStep(run))
                    yield return u;
                _paused.TryRemove(run.Id, out _);
                run.TerminalStatus = RunStatus.Completed;
                yield return EmitUpdate(run, RunUpdateEventKinds.RunCompleted, new { record = run.ToRecord(RunStatus.Completed) });
                yield break;
            }

            if (run.DirectToolAction)
            {
                await foreach (var u in EndDirectToolRunAsync(run, null, cancellationToken).ConfigureAwait(false))
                    yield return u;
                yield break;
            }

            // The model is called again: every denied call must have a result for it to read.
            foreach (var approval in run.Approvals)
            {
                if (approval.Result != ApprovalResultKind.Denied || run.Messages.Any(m => m.Role == RunMessageKind.Tool && m.ToolCallId == approval.ToolCallId)) continue;
                DenyToolCall(run, approval.ToolName, approval.ToolCallId, null, approval.DenialReason);
            }
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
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
            var resumeOutcomeBox = new TurnOutcomeBox();

            await foreach (var live in ExecuteModelTurnLiveAsync(run, resumeOutcomeBox, cancellationToken).ConfigureAwait(false))
                yield return live;

            var resumeOutcome = resumeOutcomeBox.Outcome;
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            if (resumeOutcome.Cancelled)
            {
                foreach (var u in CancelStreaming(run))
                    yield return u;
                yield break;
            }
            if (resumeOutcome.FailedReason is { } resumeFailReason)
            {
                run.AddModelErrorSpan();
                foreach (var u in FlushPendingUpdates(run))
                    yield return u;
                yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, resumeFailReason) });
                yield break;
            }
            var turn = resumeOutcome.Turn;
            run.TokenCounts = turn.TokenCounts ?? run.TokenCounts;
            await foreach (var u in DriveToolLoopAsync(run, turn, cancellationToken).ConfigureAwait(false))
                yield return u;
        }
        finally
        {
            if (steeringOpened) CloseSteering(runId);
            gate.Release();
            if (_resumeLockRefCounts.AddOrUpdate(runId, 0, (_, c) => c - 1) <= 0)
            {
                _resumeLockRefCounts.TryRemove(runId, out _);
                _resumeLocks.TryRemove(runId, out _);
            }
        }
    }
}
