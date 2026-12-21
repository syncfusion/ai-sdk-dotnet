using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The steering members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private readonly object _steerGate = new();

    private readonly Dictionary<string, List<SteerRequest>> _steering = new(StringComparer.Ordinal);

    private sealed record SteerRequest(string Text, TaskCompletionSource<bool> Taken);

    /// <summary>
    /// Steers a user message into a running run. The run takes it at the next
    /// tool-round boundary: after a
    /// model turn that asked for tool calls and ran them, before the next model call. The message
    /// is checked like a first
    /// prompt (input guardrails, <c>PromptSubmitted</c> audit) and appended to the run's messages
    /// as a user message.
    /// </summary>
    /// <param name="runId">
    /// The run to steer. It must be streaming through <see cref="RunStreamingAsync"/> or
    /// <see cref="ResumeStreamingAsync"/>.
    /// </param>
    /// <param name="text">
    /// The message.
    /// </param>
    /// <param name="cancellationToken">
    /// Withdraws the message while it waits for the run. A cancelled call removes the message from
    /// the queue and throws <c>OperationCanceledException</c>; the run is not cancelled.
    /// </param>
    /// <returns>
    /// A task that completes <c>true</c> when the run took the message, and <c>false</c> when it
    /// cannot: unknown, finished or
    /// paused run, a run that ends before the next boundary, or a message the guardrails block.
    /// Nothing is kept for a later
    /// run, so on <c>false</c> the host sends the text as a new prompt.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    public async Task<bool> SteerAsync(string runId, string text, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(text)) return false;
        var request = new SteerRequest(text, new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously));
        lock (_steerGate)
        {
            if (!_steering.TryGetValue(runId, out var queue)) return false;
            queue.Add(request);
        }
        using var registration = cancellationToken.Register(() =>
        {
            bool removed;
            lock (_steerGate) removed = _steering.TryGetValue(runId, out var queue) && queue.Remove(request);
            if (removed) request.Taken.TrySetCanceled(cancellationToken);
        });
        return await request.Taken.Task.ConfigureAwait(false);
    }

    /// <summary>
    /// Whether a run can take a steered message right now: it is streaming and not paused or
    /// finished. A synchronous hint for
    /// UIs; the run can still end before the next tool round, in which case
    /// <see cref="SteerAsync"/> completes <c>false</c>.
    /// </summary>
    /// <param name="runId">
    /// The run id.
    /// </param>
    /// <returns>
    /// <c>true</c> while steering is open for the run.
    /// </returns>
    /// <seealso cref="SfRunner"/>
    public bool CanSteer(string runId)
    {
        lock (_steerGate) return _steering.ContainsKey(runId);
    }

    private bool OpenSteering(string runId)
    {
        lock (_steerGate) return _steering.TryAdd(runId, new List<SteerRequest>());
    }

    /// <summary>
    /// Closes steering for a run. Messages still waiting are refused, never dropped silently.
    /// </summary>
    private void CloseSteering(string runId)
    {
        List<SteerRequest>? waiting;
        lock (_steerGate)
        {
            _steering.Remove(runId, out waiting);
        }
        if (waiting is null) return;
        foreach (var item in waiting) item.Taken.TrySetResult(false);
    }

    /// <summary>
    /// Takes the steered messages waiting for a run into its messages, oldest first.
    /// </summary>
    private async Task DrainSteersAsync(RunState run, CancellationToken cancellationToken)
    {
        while (true)
        {
            SteerRequest next;
            lock (_steerGate)
            {
                if (!_steering.TryGetValue(run.Id, out var queue) || queue.Count == 0) return;
                next = queue[0];
                queue.RemoveAt(0);
            }
            try
            {
                var admitted = next.Text;
                var guardrails = run.Guardrails ?? _guardrails;
                if (guardrails is not null)
                {
                    var result = await guardrails.InspectInputAsync(next.Text, _identity!, cancellationToken).ConfigureAwait(false);
                    if (result.Findings.Count > 0)
                        await EmitAuditAsync(run, ComplianceAuditEventKinds.GuardrailTriggered, new { findings = result.Findings }, cancellationToken: cancellationToken).ConfigureAwait(false);
                    var injected = result.Findings.Any(f => f.Category is not (GuardrailCategoryKind.PII or GuardrailCategoryKind.Secret or GuardrailCategoryKind.SchemaInvalid));
                    if (!result.IsAllowed && injected)
                    {
                        next.Taken.TrySetResult(false);
                        continue;
                    }
                    Absorb(run, result);
                    admitted = result.ProcessedContent;
                }
                await EmitAuditAsync(run, ComplianceAuditEventKinds.PromptSubmitted, new { prompt = admitted }, cancellationToken: cancellationToken).ConfigureAwait(false);
                run.Messages.Add(new RunMessage(RunMessageKind.User, admitted));
                next.Taken.TrySetResult(true);
            }
            catch
            {
                next.Taken.TrySetResult(false);
                throw;
            }
        }
    }
}
