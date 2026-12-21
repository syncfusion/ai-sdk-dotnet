using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The approvals members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private static void QueueApproval(RunState run, ToolDeclaration declaration, string toolCallId, JsonElement? input, string inputJson, (string DocumentId, double Confidence)? lowConfidence = null, ApprovalResolution? policy = null)
    {
        var fromPolicy = policy is { FromPolicy: true } && lowConfidence is null;
        var pending = new ApprovalRequest(
            toolCallId,
            toolCallId,
            declaration.Name,
            input,
            declaration.ExpectedBaseStateHash,
            declaration.Reversibility,
            declaration.CompensatingToolName,
            lowConfidence is null ? (fromPolicy ? ApprovalReason.ApprovalPolicy : null) : ApprovalReason.LowConfidence,
            lowConfidence?.Confidence,
            lowConfidence?.DocumentId);
        run.Pending.Add((pending, inputJson));
        // The reason text is for the event only; it is not stored with the pending approval.
        if (fromPolicy && policy!.Reason is { Length: > 0 } reasonText && JsonSerializer.SerializeToNode(pending, JsonWireFormat.Options) is System.Text.Json.Nodes.JsonObject eventPayload)
        {
            eventPayload["reasonText"] = reasonText;
            run.QueueUpdate(RunUpdateEventKinds.ApprovalRequested, eventPayload);
        }
        else
        {
            run.QueueUpdate(RunUpdateEventKinds.ApprovalRequested, pending);
        }
        run.OnApprovalRequested?.Invoke(declaration.Name, toolCallId);
    }

    /// <summary>
    /// The settled approval status of one tool call. <c>FromPolicy</c> is true when
    /// <c>ToolApproval</c> decided it; <c>IsGated</c> when a gate decided (the hooks were not
    /// called).
    /// </summary>
    private sealed record ApprovalResolution(ToolApprovalKind Status, string? Reason, bool FromPolicy, bool IsGated = false);

    private static ApprovalResolution ResolutionOf(ToolApprovalStatus? status, bool fromPolicy)
    {
        if (status is null) return new ApprovalResolution(ToolApprovalKind.NotApplicable, null, fromPolicy);
        if (!Enum.IsDefined(status.Kind)) throw new ArgumentException($"Unknown tool approval status: {status.Kind}", nameof(status));
        return new ApprovalResolution(status.Kind, string.IsNullOrEmpty(status.Reason) ? null : status.Reason, fromPolicy);
    }

    /// <summary>
    /// R8.4: the approval status of one call. The gates (a tainted run, a low-confidence document)
    /// come first and are final; then a <c>ToolApproval</c>
    /// function, a <c>ToolApproval</c> map entry, and last <c>RequiresApproval</c>. A throw fails
    /// the run with <c>runner.step_hook_failed</c> and returns <c>null</c>.
    /// </summary>
    private async Task<ApprovalResolution?> ResolveApprovalAsync(RunState run, ToolDeclaration declaration, string toolCallId, JsonElement input)
    {
        if (run.Tainted || LowConfidenceGate(run, declaration, input) is not null)
            return new ApprovalResolution(ToolApprovalKind.UserApproval, null, false, IsGated: true);
        var hook = "toolApproval";
        try
        {
            var config = run.ToolApproval;
            var messages = HistorySnapshot(run);
            if (config?.Function is { } function)
            {
                var tools = run.Tools.ToDictionary(item => item.Key, item => item.Value.Declaration, StringComparer.Ordinal);
                return ResolutionOf(await function(new ToolApprovalContext(new ToolApprovalCall(toolCallId, declaration.Name, input), tools, messages, run.ToolsContext, run.RuntimeContext)).ConfigureAwait(false), true);
            }
            if (config?.Entries is { } entries && entries.TryGetValue(declaration.Name, out var entry))
            {
                var status = entry.Function is { } entryFunction
                    ? await entryFunction(new ToolApprovalEntryContext(input, toolCallId, messages, ToolContextOf(run, declaration.Name), run.RuntimeContext)).ConfigureAwait(false)
                    : entry.Status;
                return ResolutionOf(status, true);
            }
            hook = "needsApproval";
            var required = declaration.RequiresApproval
                || (declaration.RequiresApprovalWhen is { } when && await when(new NeedsApprovalContext(input, toolCallId, messages, ToolContextOf(run, declaration.Name))).ConfigureAwait(false));
            return new ApprovalResolution(required ? ToolApprovalKind.UserApproval : ToolApprovalKind.NotApplicable, null, false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            FailHook(run, hook, ex);
            return null;
        }
    }

    /// <summary>
    /// R8.7: records a denied call. The handler does not run, the model reads <c>Tool execution
    /// denied.</c>, and <c>FullStream</c> gets <c>tool-output-denied</c>.
    /// </summary>
    private static void DenyToolCall(RunState run, string toolName, string toolCallId, string? inputJson, string? reason)
    {
        var text = string.IsNullOrEmpty(reason) ? "Tool execution denied." : $"Tool execution denied: {reason}";
        run.RecordSpan(new RunSpan(RunSpanKind.Tool, run.Spans.Count, RunSpanState.Error, toolName,
            Attributes: new Dictionary<string, string>(StringComparer.Ordinal) { ["sf.ai.tool.denied"] = "true" }));
        run.AddToolMessage(new RunMessage(RunMessageKind.Tool, text, ToolCallId: toolCallId, ToolName: toolName, IsFailed: true, ToolInputJson: inputJson), isDenied: true);
    }
}
