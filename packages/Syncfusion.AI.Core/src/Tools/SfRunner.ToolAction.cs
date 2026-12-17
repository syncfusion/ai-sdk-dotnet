using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The tool action members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// Runs one tool that a person chose in the interface as a new run, and returns the record when
    /// it pauses or ends.
    /// See <see cref="RunToolActionStreamingAsync"/> for the gates. The model is not called.
    /// </summary>
    /// <param name="action">
    /// The tool and its arguments.
    /// </param>
    /// <param name="threadId">
    /// The conversation thread, or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// The paused or finished run record.
    /// </returns>
    /// <remarks>
    /// The signature matches <c>IRunner.RunToolActionAsync</c>, so a host adapter can forward to
    /// it.
    /// </remarks>
    /// <seealso cref="SfRunner"/>
    public async Task<RunRecord> RunToolActionAsync(
        ToolActionRequest action,
        string? threadId = null,
        CancellationToken cancellationToken = default)
    {
        RunRecord? terminal = null;
        await foreach (var update in RunToolActionStreamingAsync(action, threadId, null, cancellationToken).ConfigureAwait(false))
        {
            if (update.EventKind is RunUpdateEventKinds.RunPaused
                or RunUpdateEventKinds.RunCompleted
                or RunUpdateEventKinds.RunFailed
                or RunUpdateEventKinds.RunCancelled)
            {
                terminal = JsonSerializer.Deserialize<RunRecord>(update.Payload.GetProperty("record").GetRawText(), JsonWireFormat.Options);
            }
        }
        return terminal ?? throw new InvalidOperationException("Tool action ended without a terminal event.");
    }

    /// <summary>
    /// Runs one tool that a person chose in the interface as a new run, and streams
    /// <c>RunUpdate</c> events.
    /// </summary>
    /// <remarks>
    /// Gates, in order: input guardrails (on the intent text and on the arguments), tool visibility
    /// for the identity,
    /// approval when the tool requires it (or the run is tainted), then authorization policy, the
    /// expected base state
    /// hash check, the handler, output guardrails and audit records. A tool that needs approval
    /// pauses the run like a
    /// model tool call; approve or deny it with
    /// <see cref="ResumeAsync(ResumeRequest, RunOptions, CancellationToken)"/>. The model is never
    /// called. A failed tool, or a
    /// tool the identity may not see, ends the run as failed.
    /// </remarks>
    /// <param name="action">
    /// The tool and its arguments.
    /// </param>
    /// <param name="threadId">
    /// The conversation thread, or <c>null</c>.
    /// </param>
    /// <param name="runId">
    /// An identifier to use, or <c>null</c> to generate one.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the run.
    /// </param>
    /// <returns>
    /// A stream of events. The last event carries the run record.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    public async IAsyncEnumerable<RunUpdate> RunToolActionStreamingAsync(
        ToolActionRequest action,
        string? threadId = null,
        string? runId = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        EnsureInitialized();
        await foreach (var update in StreamToolActionAsync(action, threadId, runId, cancellationToken).ConfigureAwait(false))
        {
            ObserveUpdate(update);
            yield return update;
        }
    }

    private async IAsyncEnumerable<RunUpdate> StreamToolActionAsync(
        ToolActionRequest action,
        string? threadId,
        string? runId,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (PartialRegistry.IsPartial(action.Input))
            throw new AIException("A partial structured value cannot be used as tool input. Use the value of the complete update.", AIErrorCodes.StructuredPartialNotAllowed);
        if (string.IsNullOrWhiteSpace(action.ToolName))
            throw new ArgumentException("A tool action needs a tool name.", nameof(action));
        var actionId = string.IsNullOrEmpty(action.ActionId) ? "action" : action.ActionId;
        var toolCallId = action.ToolCallId ?? $"call-a2ui-{actionId}";
        var intent = string.IsNullOrEmpty(action.SurfaceId)
            ? $"[A2UI:{actionId}:{action.ToolName}]"
            : $"[A2UI:{action.SurfaceId}:{actionId}:{action.ToolName}]";

        var run = new RunState(runId ?? _newId(), JsonWireFormat.FormatTimestamp(_timeProvider.GetUtcNow()), threadId, null,
            _runnerIdentity, _lastSequenceNumber, _outcome,
            _guardrails?.CreateRunScope(_identity));
        if (_spanTiming) run.StartTiming(_clockMs);
        BindTelemetry(run);
        run.Tools = new Dictionary<string, (ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler)>(_tools, StringComparer.Ordinal);
        run.DirectToolAction = true;
        BindRunOptions(run, null);
        run.ToolErrorPolicy = _toolErrorPolicy ?? Core.ToolErrorPolicy.Fail;
        run.Timeout = _timeout;
        run.StartTimestamp = _timeProvider.GetTimestamp();
        run.Messages.Add(new RunMessage(RunMessageKind.User, intent));
        run.PromptIndex = 0;

        yield return EmitUpdate(run, RunUpdateEventKinds.RunStarted, new { startedAt = run.StartedAt, runner = run.Runner, threadId = run.ThreadId });
        await EmitAuditAsync(run, ComplianceAuditEventKinds.PromptSubmitted, new { prompt = intent }, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (cancellationToken.IsCancellationRequested)
        {
            foreach (var u in CancelStreaming(run))
                yield return u;
            yield break;
        }

        var input = action.Input;
        var admitted = await InspectInputAsync(run, cancellationToken).ConfigureAwait(false);
        var guardrails = run.Guardrails ?? _guardrails;
        if (admitted && guardrails is not null && input.HasValue)
        {
            var inspected = await guardrails.InspectInputAsync(input.Value.GetRawText(), _identity!, cancellationToken).ConfigureAwait(false);
            if (inspected.Findings.Count > 0)
                await EmitAuditAsync(run, ComplianceAuditEventKinds.GuardrailTriggered, new { findings = inspected.Findings }, cancellationToken: cancellationToken).ConfigureAwait(false);
            admitted = Absorb(run, inspected);
            if (admitted && ParseInput(inspected.ProcessedContent) is { } sanitized)
                input = sanitized;
        }
        foreach (var u in FlushPendingUpdates(run))
            yield return u;
        if (!admitted)
        {
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run) });
            yield break;
        }

        var inputJson = input.HasValue ? input.Value.GetRawText() : "{}";
        var parsedInput = ParseInput(inputJson) ?? ParseInput("{}")!.Value;
        yield return EmitUpdate(run, RunUpdateEventKinds.ToolCall, new { toolCallId, toolName = action.ToolName, input = parsedInput });
        if (!run.Visible.Contains(action.ToolName) || !run.Tools.TryGetValue(action.ToolName, out var tool))
        {
            run.AddSpan(RunSpanKind.Tool, RunSpanState.Error, action.ToolName);
            run.AddToolMessage(new RunMessage(RunMessageKind.Tool, "unregistered tool", ToolCallId: toolCallId, ToolName: action.ToolName, IsFailed: true, ToolInputJson: inputJson), error: (AIErrorCodes.ToolNotFound, $"Tool '{action.ToolName}' is not registered."));
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            await foreach (var u in EndDirectToolRunAsync(run, RunFailureKind.PolicyBlocked, cancellationToken).ConfigureAwait(false))
                yield return u;
            yield break;
        }
        if (RejectInvalidInput(run, tool.Declaration, toolCallId, inputJson))
        {
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            await foreach (var u in EndDirectToolRunAsync(run, null, cancellationToken).ConfigureAwait(false))
                yield return u;
            yield break;
        }
        var approval = await ResolveApprovalAsync(run, tool.Declaration, toolCallId, parsedInput).ConfigureAwait(false);
        if (approval is null)
        {
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run, RunFailureKind.ModelError) });
            yield break;
        }
        if (approval.Status == ToolApprovalKind.Denied)
        {
            DenyToolCall(run, tool.Declaration.Name, toolCallId, inputJson, approval.Reason);
            foreach (var u in FlushPendingUpdates(run))
                yield return u;
            await foreach (var u in EndDirectToolRunAsync(run, RunFailureKind.PolicyBlocked, cancellationToken).ConfigureAwait(false))
                yield return u;
            yield break;
        }
        var lowConfidence = LowConfidenceGate(run, tool.Declaration, parsedInput);
        if (approval.Status == ToolApprovalKind.UserApproval || run.Tainted || lowConfidence is not null)
        {
            run.AddSpan(RunSpanKind.Approval, RunSpanState.Ok, tool.Declaration.Name);
            QueueApproval(run, tool.Declaration, toolCallId, parsedInput, inputJson, lowConfidence, approval);
            await EmitAuditAsync(run, ComplianceAuditEventKinds.ApprovalRequested, new { toolCallId, input = inputJson }, toolName: tool.Declaration.Name, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await ExecuteAsync(run, tool, toolCallId, inputJson, cancellationToken).ConfigureAwait(false);
        }
        foreach (var u in FlushPendingUpdates(run))
            yield return u;
        await foreach (var u in EndDirectToolRunAsync(run, null, cancellationToken).ConfigureAwait(false))
            yield return u;
    }

    /// <summary>
    /// Ends a tool-action run: fail when blocked or the tool failed, pause when an approval is
    /// waiting, otherwise complete.
    /// </summary>
    private async IAsyncEnumerable<RunUpdate> EndDirectToolRunAsync(
        RunState run,
        RunFailureKind? failure,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (run.Blocked)
        {
            yield return EmitUpdate(run, RunUpdateEventKinds.RunFailed, new { record = Fail(run) });
            yield break;
        }
        if (failure is null && run.Pending.Count > 0)
        {
            KeepPaused(run);
            yield return EmitUpdate(run, RunUpdateEventKinds.RunPaused, new { record = run.ToRecord(RunStatus.Running) });
            yield break;
        }
        _paused.TryRemove(run.Id, out _);
        var reason = failure ?? (run.HandlerFailed ? ToolFailureReason(run) : (RunFailureKind?)null);
        RunRecord record;
        if (reason is { } r)
        {
            run.TerminalStatus = RunStatus.Failed;
            run.FailureReason = r;
            record = run.ToRecord(RunStatus.Failed, r);
        }
        else
        {
            run.TerminalStatus = RunStatus.Completed;
            record = run.ToRecord(RunStatus.Completed);
        }
        await PersistCompletedRunToStoreAsync(record, run.Messages.Skip(run.PromptIndex).ToList(), cancellationToken).ConfigureAwait(false);
        yield return EmitUpdate(run, reason is null ? RunUpdateEventKinds.RunCompleted : RunUpdateEventKinds.RunFailed, new { record });
    }
}
