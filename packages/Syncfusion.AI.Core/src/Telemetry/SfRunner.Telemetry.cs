using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The telemetry members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    // Lets the static approval queue open an approval span for the run.
    private void BindTelemetry(RunState run)
    {
        if (_telemetry is { } telemetry) run.OnApprovalRequested = (tool, callId) => telemetry.ApprovalRequested(run.Id, tool, callId);
    }

    // Opens the run span on run.started and ends it when the run completes, fails or is cancelled.
    // A paused run keeps its span open.
    private void ObserveUpdate(RunUpdate update)
    {
        // Steering closes before the final update is yielded, so CanSteer is false once a caller
        // sees it.
        if (update.EventKind is RunUpdateEventKinds.RunCompleted or RunUpdateEventKinds.RunFailed or RunUpdateEventKinds.RunCancelled or RunUpdateEventKinds.RunPaused)
            CloseSteering(update.RunId);
        if (_telemetry is null) return;
        if (update.EventKind == RunUpdateEventKinds.RunStarted)
        {
            _telemetry.RunStarted(update.RunId, _identity?.TenantId);
        }
        else if (update.EventKind is RunUpdateEventKinds.RunCompleted or RunUpdateEventKinds.RunFailed or RunUpdateEventKinds.RunCancelled)
        {
            var record = JsonSerializer.Deserialize<RunRecord>(update.Payload.GetProperty("record").GetRawText(), JsonWireFormat.Options);
            if (record is not null) _telemetry.RunEnded(record);
        }
    }

    // Runs one guardrail stage inside a sf.ai.guardrail span.
    private async Task<GuardrailInspectionResult> InspectWithSpanAsync(RunState run, string stage, Func<Task<GuardrailInspectionResult>> inspect)
    {
        var span = _telemetry?.StartGuardrail(run.Id, stage);
        try
        {
            var result = await inspect().ConfigureAwait(false);
            span?.End(result.Findings.Count, result.NotEvaluatedStages is { Count: > 0 }, !result.IsAllowed);
            return result;
        }
        catch
        {
            span?.End(0, true, false);
            throw;
        }
    }

    private static bool IsStepSpan(RunSpan span) =>
        span.Kind == RunSpanKind.Model && (span.Attributes is null || !span.Attributes.ContainsKey("sf.ai.purpose"));

    /// <summary>
    /// RG-11: opens the next step. The index counts the model spans without a purpose so far, so it
    /// continues after a resume.
    /// </summary>
    private IEnumerable<RunUpdate> StartStep(RunState run)
    {
        if (!run.ShouldEmitStepEvents) yield break;
        var index = run.Spans.Count(IsStepSpan);
        run.OpenStep = (index, []);
        yield return EmitUpdate(run, RunUpdateEventKinds.StepStarted, new { stepIndex = index });
    }

    /// <summary>
    /// RG-11: closes the open step with the usage and finish reason of its model span. Nothing when
    /// no step is open.
    /// </summary>
    private IEnumerable<RunUpdate> FinishStep(RunState run)
    {
        if (run.OpenStep is not { } open) yield break;
        run.OpenStep = null;
        var span = run.Spans.Where(IsStepSpan).Skip(open.Index).FirstOrDefault();
        yield return EmitUpdate(run, RunUpdateEventKinds.StepFinished, new
        {
            stepIndex = open.Index,
            finishReason = span?.FinishReason is { } reason ? FinishReasons.ToWire(reason) : null,
            usage = span?.TokenCounts,
            toolCallIds = open.ToolCallIds,
        });
    }

    private RunUpdate EmitUpdate(RunState run, string eventKind, object payload)
    {
        run.SequenceNumber++;
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload, JsonWireFormat.Options));
        return new RunUpdate(
            run.Id,
            run.SequenceNumber,
            eventKind,
            doc.RootElement.Clone(),
            JsonWireFormat.FormatTimestamp(_timeProvider.GetUtcNow()));
    }

    private IEnumerable<RunUpdate> FlushPendingUpdates(RunState run)
    {
        while (true)
        {
            (string EventKind, object Payload) next;
            lock (run.PendingUpdates)
            {
                if (run.PendingUpdates.Count == 0)
                    yield break;
                next = run.PendingUpdates.Dequeue();
            }
            yield return EmitUpdate(run, next.EventKind, next.Payload);
        }
    }
}
