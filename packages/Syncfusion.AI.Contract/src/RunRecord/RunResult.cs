using System.Text.Json;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Contract;

/// <summary>
/// The answer of a run, read directly. Built from the run record plus what the update stream
/// carried. The getters are computed once, on first read.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var turn = new ModelTurn(Text: "Rome.", TokenCounts: new ModelTokenCounts(12, 3));
/// var runner = new SfRunner(new DelegateProvider { Complete = (messages, tools, ct) =&gt;
/// Task.FromResult(turn) });
/// RunResult result = await runner.GenerateAsync("Capital of Italy?");
/// Console.WriteLine(result.Text); // Rome.
/// Console.WriteLine(result.Status); // Completed
/// Console.WriteLine(result.Usage.TotalTokens); // 15
/// </code>
/// </example>
/// <seealso cref="AIException"/>
/// <seealso cref="RunCanceledException"/>
/// <seealso cref="FinishEvent"/>
public sealed class RunResult
{
    private readonly IReadOnlyDictionary<string, string>? _toolInputsJson;
    private readonly IReadOnlyDictionary<string, string>? _toolValuesJson;
    private readonly bool _hasOutputSchema;
    private readonly string? _outputKey;
    private readonly Func<JsonElement, JsonElement>? _outputTransform;
    private IReadOnlyList<RunToolCall>? _toolCalls;
    private IReadOnlyList<RunToolResult>? _toolResults;
    private RunUsage? _usage;
    private IReadOnlyList<RunStep>? _steps;
    private IReadOnlyList<string>? _warnings;
    private IReadOnlyList<RunMessage>? _responseMessages;
    private (JsonElement? Value, bool Done) _output;
    private (AIException? Value, bool Done) _error;

    private readonly IReadOnlyList<ModelResponseMetadata?>? _responses;
    private readonly IReadOnlyList<JsonObject?>? _rawUsages;

    private RunResult(RunRecord record, IReadOnlyDictionary<string, string>? toolInputsJson, bool hasOutputSchema, IReadOnlyDictionary<string, JsonObject>? providerMetadata, IReadOnlyDictionary<string, string>? toolValuesJson, string? outputKey, Func<JsonElement, JsonElement>? outputTransform, IReadOnlyList<ModelResponseMetadata?>? responses, IReadOnlyList<JsonObject?>? rawUsages)
    {
        _responses = responses;
        _rawUsages = rawUsages;
        _outputKey = outputKey;
        _outputTransform = outputTransform;
        Record = record;
        _toolInputsJson = toolInputsJson;
        _toolValuesJson = toolValuesJson;
        _hasOutputSchema = hasOutputSchema;
        ProviderMetadata = providerMetadata;
        var assistants = record.Messages.Where(m => m.Role == RunMessageKind.Assistant && !m.IsPartial).ToList();
        Text = assistants.LastOrDefault(m => !string.IsNullOrEmpty(m.Text))?.Text ?? "";
        ReasoningText = assistants.LastOrDefault(m => !string.IsNullOrEmpty(m.Reasoning))?.Reasoning;
        IsPaused = record.Status == RunStatus.Running && record.PendingApprovals is { Count: > 0 };
    }

    /// <summary>
    /// The public run record, unchanged.
    /// </summary>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="RunRecord"/>
    public RunRecord Record { get; }

    /// <summary>
    /// The status of the record. A run that waits for an approval is
    /// <see cref="RunStatus.Running"/>; check <see cref="IsPaused"/>.
    /// </summary>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="RunStatus"/>
    public RunStatus Status => Record.Status;

    /// <summary>
    /// <c>true</c> when the run waits for an approval. Resume it with
    /// <c>ResumeAsync(ResumeRequest)</c>.
    /// </summary>
    /// <seealso cref="RunResult"/>
    public bool IsPaused { get; }

    /// <summary>
    /// Why the loop ended, or <c>null</c> on a failed or cancelled run.
    /// </summary>
    /// <seealso cref="RunResult"/>
    public StoppedBy? StoppedBy => IsPaused ? Contract.StoppedBy.Approval
        : Record.Status != RunStatus.Completed ? null
        : Record.Attributes is { } a && a.TryGetValue("sf.ai.stopped_by", out var v) && v == "stop-condition" ? Contract.StoppedBy.StopCondition
        : Contract.StoppedBy.Model;

    /// <summary>
    /// The last assistant message that is not partial, or an empty string.
    /// </summary>
    /// <seealso cref="RunResult"/>
    public string Text { get; }

    /// <summary>
    /// The reasoning of the last assistant message that has one, or <c>null</c>.
    /// </summary>
    /// <seealso cref="RunResult"/>
    public string? ReasoningText { get; }

    /// <summary>
    /// Every tool call of the run, in order. The input is <c>{}</c> when the stream did not carry
    /// it.
    /// </summary>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="RunToolCall"/>
    public IReadOnlyList<RunToolCall> ToolCalls => _toolCalls ??= Record.Messages
        .Where(m => m.Role == RunMessageKind.Tool)
        .Select(m => new RunToolCall(m.ToolCallId ?? "", m.ToolName ?? "", _toolInputsJson is not null && _toolInputsJson.TryGetValue(m.ToolCallId ?? "", out var json) ? json : "{}"))
        .ToList();

    /// <summary>
    /// What each tool call returned, in order.
    /// </summary>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="RunToolResult"/>
    public IReadOnlyList<RunToolResult> ToolResults => _toolResults ??= Record.Messages
        .Where(m => m.Role == RunMessageKind.Tool)
        .Select(m => new RunToolResult(m.ToolCallId ?? "", m.ToolName ?? "", m.Text ?? "", m.IsFailed,
            _toolValuesJson is not null && _toolValuesJson.TryGetValue(m.ToolCallId ?? "", out var valueJson) ? valueJson : null))
        .ToList();

    /// <summary>
    /// The total over every model span, follow-up and repair calls included.
    /// </summary>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="RunUsage"/>
    /// <seealso cref="RunSteps"/>
    public RunUsage Usage => _usage ??= RunSteps.Usage(Record);

    /// <summary>
    /// The finish reason of the last step, or <c>null</c>.
    /// </summary>
    /// <seealso cref="RunResult"/>
    public FinishReason? FinishReason => Steps.LastOrDefault(s => s.FinishReason is not null)?.FinishReason;

    /// <summary>
    /// The steps of the run.
    /// </summary>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="RunStep"/>
    /// <seealso cref="RunSteps"/>
    public IReadOnlyList<RunStep> Steps => _steps ??= RunSteps.From(Record, _toolInputsJson, _toolValuesJson, _responses, _rawUsages);

    /// <summary>
    /// What the provider said about the last step's response, or <c>null</c>. <c>null</c> on a
    /// result built from a stored record. Never part of the record.
    /// </summary>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="ModelResponseMetadata"/>
    public ModelResponseMetadata? Response => Steps.LastOrDefault()?.Response;

    /// <summary>
    /// The warning codes of the run: the steps' codes in step order, then the run's own, without
    /// duplicates.
    /// </summary>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="RunSteps"/>
    public IReadOnlyList<string> Warnings => _warnings ??= Steps.SelectMany(s => s.Warnings).Concat(RunSteps.WarningCodes(Record.Attributes)).Distinct().ToList();

    /// <summary>
    /// The assistant and tool messages the run added, in order. Pass them after the earlier
    /// messages to continue the conversation. Tool messages keep the call's input in
    /// <c>ToolInputJson</c>; it is <c>{}</c> on a result built from a stored record.
    /// </summary>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="RunMessage"/>
    public IReadOnlyList<RunMessage> ResponseMessages => _responseMessages ??= Steps.SelectMany(step =>
        new[] { new RunMessage(RunMessageKind.Assistant, step.Text) }
            .Concat(step.ToolResults.Select((r, i) => new RunMessage(RunMessageKind.Tool, r.Output, ToolCallId: r.ToolCallId, ToolName: r.ToolName, IsFailed: r.IsFailed, ToolInputJson: step.ToolCalls[i].InputJson)))).ToList();

    /// <summary>
    /// The parsed final text when an output schema is set and the text is valid JSON; otherwise
    /// <c>null</c>.
    /// </summary>
    /// <seealso cref="RunResult"/>
    public JsonElement? Output
    {
        get
        {
            if (!_output.Done)
            {
                JsonElement? value = null;
                if (_hasOutputSchema && Text.Length > 0)
                {
                    try
                    {
                        value = JsonDocument.Parse(Text).RootElement.Clone();
                        if (_outputTransform is not null) value = _outputTransform(value.Value);
                        if (_outputKey is not null)
                            value = value is { ValueKind: JsonValueKind.Object } o && o.TryGetProperty(_outputKey, out var inner) ? inner.Clone() : null;
                    }
                    catch (JsonException) { value = null; }
                }
                _output = (value, true);
            }
            return _output.Value;
        }
    }

    /// <summary>
    /// Reads <see cref="Output"/> as <typeparamref name="T"/>, with web JSON defaults (the names
    /// <c>Output.Object&lt;T&gt;()</c> puts in the schema).
    /// </summary>
    /// <typeparam name="T">
    /// The type to read.
    /// </typeparam>
    /// <returns>
    /// The value, or <c>default</c> when <see cref="Output"/> is <c>null</c>.
    /// </returns>
    /// <exception cref="JsonException">
    /// The output cannot be read as <typeparamref name="T"/>.
    /// </exception>
    /// <seealso cref="RunResult"/>
    public T? OutputAs<T>() => Output is { } o ? o.Deserialize<T>(TypeSchemaGenerator.DefaultOptions()) : default;

    /// <summary>
    /// Why the run failed, with <c>DocsUrl</c> and a link back to this result, or <c>null</c>
    /// unless the status is <see cref="RunStatus.Failed"/>.
    /// </summary>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="AIException"/>
    public AIException? Error
    {
        get
        {
            if (!_error.Done)
            {
                AIException? value = null;
                if (Record.Status == RunStatus.Failed && Record.Error is { } e)
                    value = new AIException(e.Message, e.Code, details: new AIExceptionOptions { StatusCode = e.StatusCode, IsRetryable = e.IsRetryable == true, Result = this });
                _error = (value, true);
            }
            return _error.Value;
        }
    }

    /// <summary>
    /// What the last model turn returned beyond the typed result, or <c>null</c>. Never part of the
    /// record.
    /// </summary>
    /// <seealso cref="RunResult"/>
    public IReadOnlyDictionary<string, JsonObject>? ProviderMetadata { get; }

    /// <summary>
    /// Throws <see cref="Error"/> when the run failed; does nothing otherwise.
    /// </summary>
    /// <exception cref="AIException">
    /// The run failed.
    /// </exception>
    /// <seealso cref="RunResult"/>
    public void ThrowIfFailed()
    {
        if (Error is { } error) throw error;
    }

    /// <summary>
    /// Builds a result from a run record.
    /// </summary>
    /// <param name="record">
    /// The record of a terminal or paused run.
    /// </param>
    /// <param name="settings">
    /// Tool inputs and values, provider metadata, responses and the output options, or
    /// <c>null</c> for none.
    /// </param>
    /// <returns>
    /// The result.
    /// </returns>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="RunRecord"/>
    /// <seealso cref="RunResultOptions"/>
    public static RunResult From(RunRecord record, RunResultOptions? settings = null)
    {
        ArgumentNullException.ThrowIfNull(record);
        settings ??= new RunResultOptions();
        return new RunResult(record, settings.ToolInputsJson, settings.HasOutputSchema, settings.ProviderMetadata, settings.ToolValuesJson, settings.OutputKey, settings.OutputTransform, settings.Responses, settings.RawUsages);
    }
}
