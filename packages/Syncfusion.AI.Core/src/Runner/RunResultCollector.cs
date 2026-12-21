using System.Text.Json;
using System.Threading.Channels;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Collects what a <see cref="RunResult"/> needs while a run's updates go by: tool inputs and the
/// last record.
/// </summary>
internal sealed class RunResultCollector(bool hasOutputSchema, TurnCapture capture, string? outputKey = null, OutputSchema? output = null)
{
    private readonly Dictionary<string, string> _inputs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);
    private RunRecord? _record;

    public void Observe(RunUpdate update)
    {
        if (update.EventKind == RunUpdateEventKinds.ToolCall)
        {
            if (update.Payload.TryGetProperty("toolCallId", out var id) && id.ValueKind == JsonValueKind.String
                && update.Payload.TryGetProperty("input", out var input) && input.ValueKind == JsonValueKind.Object)
                _inputs[id.GetString()!] = input.GetRawText();
        }
        else if (update.EventKind == RunUpdateEventKinds.ToolResult)
        {
            if (update.Payload.TryGetProperty("toolCallId", out var id) && id.ValueKind == JsonValueKind.String
                && update.Payload.TryGetProperty("value", out var value) && value.ValueKind != JsonValueKind.Null)
                _values[id.GetString()!] = value.GetRawText();
        }
        else if (update.EventKind is RunUpdateEventKinds.RunPaused or RunUpdateEventKinds.RunCompleted or RunUpdateEventKinds.RunFailed or RunUpdateEventKinds.RunCancelled)
        {
            _record = JsonSerializer.Deserialize<RunRecord>(update.Payload.GetProperty("record").GetRawText(), JsonWireFormat.Options);
        }
    }

    public RunResult Result() =>
        RunResult.From(_record ?? throw new InvalidOperationException("The run ended without a run record."), new RunResultOptions
        {
            ToolInputsJson = _inputs,
            HasOutputSchema = hasOutputSchema,
            ProviderMetadata = capture.Metadata,
            ToolValuesJson = _values,
            OutputKey = outputKey,
            OutputTransform = output is { IsStrict: true, SchemaJson: { } schemaJson }
                ? answer => { using var schema = JsonDocument.Parse(ToolInputSchema.NormalizeOutputSchema(schemaJson)!); return StrictOutputSchema.StripAddedNulls(schema.RootElement, answer); }
                : null,
            Responses = capture.Responses,
            RawUsages = capture.ShouldIncludeRawUsage ? capture.RawUsages : null,
        });
}
