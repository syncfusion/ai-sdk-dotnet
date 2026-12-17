using System.Text.Json;

namespace Syncfusion.AI.Contract;

/// <summary>
/// Reads the payload of a <see cref="RunUpdate"/> as the typed record of its
/// <see cref="RunUpdate.EventKind"/>.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var turn = new ModelTurn(Text: "Rome.", TokenCounts: new ModelTokenCounts(12, 3));
/// var runner = new SfRunner(new DelegateProvider { Complete = (messages, tools, ct) =&gt;
/// Task.FromResult(turn) });
/// await foreach (var update in runner.RunStreamingAsync("Capital of Italy?"))
/// {
///     var payload = RunUpdatePayloads.Read(update);
///     Console.WriteLine($"{update.EventKind} {payload.GetType().Name}");
/// }
/// // run.started RunStartedPayload
/// // span.recorded SpanRecordedPayload
/// // text.delta TextDeltaPayload (and more, up to the final event)
/// </code>
/// </example>
/// <seealso cref="StrictOutputSchema"/>
public static class RunUpdatePayloads
{
    /// <summary>
    /// Reads the payload as a typed record.
    /// </summary>
    /// <param name="update">
    /// The update.
    /// </param>
    /// <returns>
    /// The payload record of the update's event kind.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The event kind is not in <see cref="RunUpdateEventKinds.All"/>.
    /// </exception>
    /// <seealso cref="RunUpdatePayloads"/>
    /// <seealso cref="RunUpdatePayload"/>
    /// <seealso cref="RunUpdate"/>
    public static RunUpdatePayload Read(RunUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        var p = update.Payload;
        string? Str(string name) => p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        bool Flag(string name) => p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
        T Get<T>(string name) => JsonSerializer.Deserialize<T>(p.GetProperty(name).GetRawText(), JsonWireFormat.Options)!;
        T? Opt<T>(string name) where T : class => p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Object ? JsonSerializer.Deserialize<T>(v.GetRawText(), JsonWireFormat.Options) : null;
        return update.EventKind switch
        {
            RunUpdateEventKinds.RunStarted => new RunStartedPayload(Str("startedAt")!, Str("threadId")),
            RunUpdateEventKinds.RunCompleted or RunUpdateEventKinds.RunFailed or RunUpdateEventKinds.RunCancelled or RunUpdateEventKinds.RunPaused
                => new RunRecordPayload(Get<RunRecord>("record")),
            RunUpdateEventKinds.StepStarted => new StepStartedPayload(p.GetProperty("stepIndex").GetInt32()),
            RunUpdateEventKinds.StepFinished => new StepFinishedPayload(p.GetProperty("stepIndex").GetInt32(), Str("finishReason") is { } finishText ? FinishReasons.Parse(finishText) : null, Opt<ModelTokenCounts>("usage"),
                p.TryGetProperty("toolCallIds", out var ids) && ids.ValueKind == JsonValueKind.Array ? ids.EnumerateArray().Select(i => i.GetString()!).ToList() : []),
            RunUpdateEventKinds.TextDelta => new TextDeltaPayload(Str("text"), Str("reasoning")),
            RunUpdateEventKinds.ReasoningStart or RunUpdateEventKinds.ReasoningEnd => new ReasoningBlockPayload(Str("id")!),
            RunUpdateEventKinds.ReasoningDelta => new ReasoningDeltaPayload(Str("id")!, Str("text")!),
            RunUpdateEventKinds.ToolCall => new ToolCallPayload(Str("toolCallId")!, Str("toolName")!, p.GetProperty("input").Clone()),
            RunUpdateEventKinds.ToolResult => new ToolResultPayload(Str("toolCallId")!, Str("toolName")!, Str("text"), Flag("failed"),
                p.TryGetProperty("value", out var value) && value.ValueKind != JsonValueKind.Null ? value.Clone() : null,
                p.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object ? new ToolResultError(error.GetProperty("code").GetString()!, error.GetProperty("message").GetString()!) : null,
                Flag("denied")),
            RunUpdateEventKinds.ToolInputStart => new ToolInputStartPayload(Str("id")!, Str("toolName")!),
            RunUpdateEventKinds.ToolInputDelta => new ToolInputDeltaPayload(Str("id")!, Str("delta")!),
            RunUpdateEventKinds.ToolInputEnd => new ToolInputEndPayload(Str("id")!),
            RunUpdateEventKinds.ApprovalRequested => new ApprovalRequestedPayload(JsonSerializer.Deserialize<ApprovalRequest>(p.GetRawText(), JsonWireFormat.Options)!),
            RunUpdateEventKinds.ApprovalDecided => new ApprovalDecidedPayload(JsonSerializer.Deserialize<ApprovalEvent>(p.GetRawText(), JsonWireFormat.Options)!),
            RunUpdateEventKinds.SpanRecorded => new SpanRecordedPayload(Get<RunSpan>("span")),
            _ => throw new ArgumentException($"'{update.EventKind}' is not a known event kind.", nameof(update)),
        };
    }
}
