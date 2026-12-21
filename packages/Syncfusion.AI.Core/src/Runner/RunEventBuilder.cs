using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Turns the updates of one run into the typed events of <c>FullStream</c>.
/// </summary>
internal sealed class RunEventBuilder(RunResultCollector collector)
{
    private sealed class OpenStep
    {
        public StringBuilder Text { get; } = new();
        public List<RunToolCall> Calls { get; } = [];
        public List<RunToolResult> Results { get; } = [];
    }

    private readonly Dictionary<string, string> _inputs = new(StringComparer.Ordinal);
    private OpenStep? _step;

    /// <summary>
    /// Returns the events one update gives. The collector has already seen the update.
    /// </summary>
    public IEnumerable<RunEvent> Next(RunUpdate update)
    {
        var p = update.Payload;
        switch (update.EventKind)
        {
            case RunUpdateEventKinds.RunStarted:
                yield return new StartEvent();
                break;
            case RunUpdateEventKinds.StepStarted:
                _step = new OpenStep();
                yield return new StartStepEvent(p.GetProperty("stepIndex").GetInt32());
                break;
            case RunUpdateEventKinds.TextDelta:
                if (p.TryGetProperty("reasoning", out var reasoning) && reasoning.ValueKind == JsonValueKind.String)
                    yield return new ReasoningDeltaEvent(reasoning.GetString()!);
                if (p.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String && text.GetString() is { Length: > 0 } piece)
                {
                    _step?.Text.Append(piece);
                    yield return new TextDeltaEvent(piece);
                }
                break;
            case RunUpdateEventKinds.ToolInputStart:
                yield return new ToolInputStartEvent(p.GetProperty("id").GetString()!, p.GetProperty("toolName").GetString()!);
                break;
            case RunUpdateEventKinds.ToolInputDelta:
                yield return new ToolInputDeltaEvent(p.GetProperty("id").GetString()!, p.GetProperty("delta").GetString()!);
                break;
            case RunUpdateEventKinds.ToolInputEnd:
                yield return new ToolInputEndEvent(p.GetProperty("id").GetString()!);
                break;
            case RunUpdateEventKinds.ToolCall:
                {
                    var call = new RunToolCall(p.GetProperty("toolCallId").GetString()!, p.GetProperty("toolName").GetString()!,
                        p.TryGetProperty("input", out var input) && input.ValueKind == JsonValueKind.Object ? input.GetRawText() : "{}");
                    _step?.Calls.Add(call);
                    _inputs[call.ToolCallId] = call.InputJson;
                    yield return new ToolCallEvent(call.ToolCallId, call.ToolName, call.InputJson);
                    break;
                }
            case RunUpdateEventKinds.ApprovalRequested:
                {
                    var id = p.GetProperty("toolCallId").GetString()!;
                    yield return new ToolApprovalRequestEvent(id, p.GetProperty("toolName").GetString()!, _inputs.GetValueOrDefault(id, "{}"),
                        p.TryGetProperty("reasonText", out var reasonText) && reasonText.ValueKind == JsonValueKind.String ? reasonText.GetString()
                            : p.TryGetProperty("reason", out var reason) && reason.ValueKind == JsonValueKind.String && reason.GetString() != "approval_policy" ? reason.GetString() : null);
                    break;
                }
            case RunUpdateEventKinds.ToolResult:
                {
                    var id = p.GetProperty("toolCallId").GetString()!;
                    var name = p.GetProperty("toolName").GetString()!;
                    var output = p.TryGetProperty("text", out var outputText) && outputText.ValueKind == JsonValueKind.String ? outputText.GetString()! : "";
                    var failed = p.TryGetProperty("failed", out var failedFlag) && failedFlag.ValueKind == JsonValueKind.True;
                    _step?.Results.Add(new RunToolResult(id, name, output, failed,
                        p.TryGetProperty("value", out var value) && value.ValueKind != JsonValueKind.Null ? value.GetRawText() : null));
                    var inputJson = _inputs.GetValueOrDefault(id, "{}");
                    if (p.TryGetProperty("error", out var failure) && failure.ValueKind == JsonValueKind.Object)
                        yield return new ToolErrorEvent(id, name, inputJson, new AIException(failure.GetProperty("message").GetString()!, failure.GetProperty("code").GetString()!));
                    else if (p.TryGetProperty("denied", out var denied) && denied.ValueKind == JsonValueKind.True)
                        yield return new ToolOutputDeniedEvent(id, name);
                    else
                        yield return new ToolResultEvent(id, name, inputJson, output, failed);
                    break;
                }
            case RunUpdateEventKinds.StepFinished:
                {
                    var open = _step;
                    _step = null;
                    int? Count(string name) => p.TryGetProperty("usage", out var u) && u.ValueKind == JsonValueKind.Object && u.TryGetProperty(name, out var n) && n.ValueKind == JsonValueKind.Number ? n.GetInt32() : null;
                    var usage = new RunUsage(Count("input") ?? 0, Count("output") ?? 0, (Count("input") ?? 0) + (Count("output") ?? 0), Count("cachedInput"), Count("cacheWriteInput"), Count("reasoningOutput"));
                    FinishReason? reason = p.TryGetProperty("finishReason", out var fr) && fr.ValueKind == JsonValueKind.String ? FinishReasons.Parse(fr.GetString()) : null;
                    var step = new RunStep(p.GetProperty("stepIndex").GetInt32(), open?.Text.ToString() ?? "", open?.Calls ?? [], open?.Results ?? [], usage, reason);
                    yield return new FinishStepEvent(step, reason, usage);
                    break;
                }
            case RunUpdateEventKinds.RunCompleted:
            case RunUpdateEventKinds.RunPaused:
                {
                    var result = collector.Result();
                    yield return new FinishEvent(result.FinishReason, result.Usage, result.StoppedBy, result);
                    break;
                }
            case RunUpdateEventKinds.RunCancelled:
                yield return new AbortEvent();
                break;
            case RunUpdateEventKinds.RunFailed:
                if (collector.Result().Error is { } error) yield return new ErrorEvent(error);
                break;
        }
    }
}
