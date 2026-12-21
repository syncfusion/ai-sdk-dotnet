using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The guardrails members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private async Task<bool> InspectInputAsync(RunState run, CancellationToken cancellationToken)
    {
        await DeclarationsAsync(run, cancellationToken).ConfigureAwait(false);
        var guardrails = run.Guardrails ?? _guardrails;
        if (guardrails is null) return true;
        var idx = run.PromptIndex;
        var result = await InspectWithSpanAsync(run, "input", () => guardrails.InspectInputAsync(run.Messages[idx].Text ?? "", _identity!, cancellationToken)).ConfigureAwait(false);
        run.Messages[idx] = run.Messages[idx] with { Text = result.ProcessedContent };
        if (result.Findings.Count > 0)
            await EmitAuditAsync(run, ComplianceAuditEventKinds.GuardrailTriggered, new { findings = result.Findings }, cancellationToken: cancellationToken).ConfigureAwait(false);
        return Absorb(run, result);
    }

    // Records the safety stages that did not evaluate. Returns true when the guardrails asked to
    // end the run because of it.
    private static bool RecordNotEvaluated(RunState run, GuardrailInspectionResult result)
    {
        if (result.NotEvaluatedStages is not { Count: > 0 } stages) return false;
        var fresh = stages.Select(item => $"{item.Stage}:{item.Reason}").Where(entry => !run.NotEvaluatedStages.Contains(entry)).ToList();
        if (fresh.Count > 0)
        {
            run.NotEvaluatedStages.AddRange(fresh);
            var attributes = new Dictionary<string, string>(StringComparer.Ordinal) { ["sf.ai.guardrail.state"] = "not_evaluated" };
            if (result.ShouldFailOnNotEvaluated) attributes["sf.ai.error.code"] = AIErrorCodes.GuardrailNotEvaluated;
            run.RecordSpan(new RunSpan(RunSpanKind.Guardrail, run.Spans.Count, result.ShouldFailOnNotEvaluated ? RunSpanState.Error : RunSpanState.Ok, Attributes: attributes));
        }
        return result.ShouldFailOnNotEvaluated;
    }

    private static bool Absorb(RunState run, GuardrailInspectionResult result)
    {
        if (RecordNotEvaluated(run, result)) run.Blocked = true;
        run.Findings.AddRange(result.Findings);
        var injectedFindings = result.Findings.Where(f => f.Category is not (GuardrailCategoryKind.PII or GuardrailCategoryKind.Secret or GuardrailCategoryKind.SchemaInvalid)).ToList();
        if (injectedFindings.Count > 0)
        {
            var allSanitized = injectedFindings.All(f => f.ActionTaken == GuardrailActionKind.Sanitize);
            run.AddSpan(RunSpanKind.Guardrail, allSanitized ? RunSpanState.Ok : RunSpanState.Error);
        }
        if (result.ShouldRequireToolApproval) run.Tainted = true;
        if (result.RequiresLocalModel) run.ForceRouteToLocalModel = true;
        if (!result.IsAllowed && injectedFindings.Count > 0) run.Blocked = true;
        return !run.Blocked;
    }

    private async Task EmitAuditAsync(
        RunState run,
        string eventType,
        object payload,
        string? toolName = null,
        string? approvalActorId = null,
        bool? approved = null,
        CancellationToken cancellationToken = default)
    {
        if (_auditSink is null || _identity is null) return;
        var record = new ComplianceAuditRecord(
            _newId(),
            _timeProvider.GetUtcNow(),
            _identity.TenantId,
            _identity.UserId,
            run.Id,
            eventType,
            run.Route?.ModelId,
            toolName,
            approvalActorId,
            approved,
            JsonCanonicalizer.ComputeSha256(payload),
            "",
            "");
        await _auditSink.WriteAuditRecordAsync(record, cancellationToken).ConfigureAwait(false);
    }

    private RunRecord Fail(RunState run, RunFailureKind? reason = null)
    {
        _paused.TryRemove(run.Id, out _);
        run.TerminalStatus = RunStatus.Failed;
        run.FailureReason = reason ?? RunFailureKind.PolicyBlocked;
        return run.ToRecord(RunStatus.Failed, run.FailureReason);
    }
}
