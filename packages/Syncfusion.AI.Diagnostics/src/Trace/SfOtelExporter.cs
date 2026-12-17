using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Turns the trace spans of a run into OpenTelemetry spans, with attributes and an estimated cost.
/// </summary>
/// <remarks>
/// Content attributes (prompt, answer, tool arguments and results) that are on a span are exported
/// only when <see cref="ShouldRecordInputs"/> (inputs) or <see cref="ShouldRecordOutputs"/>
/// (outputs) is turned on.
/// Then they pass the private-data redactor first, the span gets <c>sf.ai.trace_redacted</c>, and a
/// one-time warning is written. The exporter does not
/// copy message text into spans; use the <c>telemetry</c> option of the runner for live content.
/// </remarks>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
/// using Syncfusion.AI.Diagnostics;
///
/// var turn = new ModelTurn(Text: "Rome.");
/// var runner = new SfRunner(new DelegateProvider { Complete = (messages, tools, ct) =&gt;
/// Task.FromResult(turn) });
/// var run = await runner.RunAsync("Capital of Italy?");
///
/// var exporter = new SfOtelExporter(new SfOtelExporterOptions { Feature = "support-chat" });
/// var spans = exporter.ExportRun(run, tenantId: "tenant-1");
/// Console.WriteLine(spans.Count &gt; 0); // True
/// </code>
/// </example>
/// 
/// <seealso cref="SfOtelExporterOptions"/>
public sealed class SfOtelExporter
{
    /// <summary>
    /// The default name of the activity source: <c>Syncfusion.AI.Sdk</c>.
    /// </summary>
    /// <seealso cref="SfOtelExporter"/>
    public const string DefaultActivitySourceName = "Syncfusion.AI.Sdk";

    private readonly Dictionary<string, ModelPricingTable> _pricingByModel = new(StringComparer.OrdinalIgnoreCase);
    private int _warned;

    /// <summary>Creates the exporter.</summary>
    /// <param name="settings">The prices, the source, the names, the content settings and the
    /// warning receiver, or <c>null</c> for the defaults.</param>
    /// <seealso cref="SfOtelExporterOptions"/>
    public SfOtelExporter(SfOtelExporterOptions? settings = null)
    {
        settings ??= new SfOtelExporterOptions();
        ShouldRedact = settings.ShouldRedact;
        UsageTelemetry.Track(UsageTelemetry.OtelExporter);
        _warn = settings.Warn ?? Console.Error.WriteLine;
        if (settings.PricingTable is not null)
        {
            foreach (var rate in settings.PricingTable)
                _pricingByModel[rate.ModelId] = rate;
        }
        ActivitySource = settings.ActivitySource;
        Feature = settings.Feature;
        ControlId = settings.ControlId;
        DefaultProvider = settings.DefaultProvider;
        DefaultModelId = settings.DefaultModelId;
        ShouldRecordInputs = settings.ShouldRecordInputs ?? false;
        ShouldRecordOutputs = settings.ShouldRecordOutputs ?? false;
    }

    /// <summary>
    /// Gets the activity source, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfOtelExporter"/>
    public ActivitySource? ActivitySource { get; }
    /// <summary>
    /// Gets the feature name, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfOtelExporter"/>
    public string? Feature { get; }
    /// <summary>
    /// Gets the control, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfOtelExporter"/>
    public string? ControlId { get; }
    /// <summary>
    /// Gets the default provider, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfOtelExporter"/>
    public string? DefaultProvider { get; }
    /// <summary>
    /// Gets the default model, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfOtelExporter"/>
    public string? DefaultModelId { get; }
    /// <summary>Gets whether input content attributes (system instructions, prompt, tool arguments)
    /// are exported.</summary>
    /// <seealso cref="SfOtelExporter"/>
    public bool ShouldRecordInputs { get; }
    /// <summary>Gets whether output content attributes (answer, tool results) are
    /// exported.</summary>
    /// <seealso cref="SfOtelExporter"/>
    public bool ShouldRecordOutputs { get; }
    /// <summary>Gets whether captured content is masked before it is exported.</summary>
    /// <seealso cref="SfOtelExporter"/>
    public bool ShouldRedact { get; }
    private readonly Action<string> _warn;

    /// <summary>
    /// Estimates the cost of a model call.
    /// </summary>
    /// <param name="modelId">
    /// The model, or <c>null</c>.
    /// </param>
    /// <param name="tokenCounts">
    /// The tokens, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The cost in US dollars, or <c>null</c> if the model has no price or the tokens are unknown.
    /// </returns>
    internal decimal? ComputeEstimatedCostUsd(string? modelId, ModelTokenCounts? tokenCounts)
    {
        if (string.IsNullOrEmpty(modelId) || tokenCounts is null)
            return null;
        if (!_pricingByModel.TryGetValue(modelId, out var pricing))
            return null;
        return pricing.EstimateCostUsd(tokenCounts);
    }

    private void WarnContentOnce()
    {
        if (Interlocked.Exchange(ref _warned, 1) != 0) return;
        _warn(ShouldRedact
            ? "Syncfusion AI SfOtelExporter: content capture is on. Prompts, answers and tool data are exported with private data masked. Do not enable it in production without a retention policy."
            : "Syncfusion AI SfOtelExporter: content capture is on and Redact is off. Prompts, answers and tool data are exported unmasked. Do not enable it in production.");
    }

    /// <summary>Builds the attributes of a span.</summary>
    /// <param name="run">The run.</param>
    /// <param name="span">The span.</param>
    /// <param name="tenantId">The tenant, or <c>null</c>.</param>
    /// <param name="feature">The feature name, or <c>null</c> to use the exporter's.</param>
    /// <param name="controlId">The control, or <c>null</c> to use the exporter's.</param>
    /// <param name="recordInputsOverride"><c>true</c> or <c>false</c> to decide for this span
    /// whether input content is added, or <c>null</c> to use the exporter's setting.</param>
    /// <param name="recordOutputsOverride"><c>true</c> or <c>false</c> to decide for this span
    /// whether output content is added, or <c>null</c> to use the exporter's setting.</param>
    /// <returns>The attributes.</returns>
    internal IReadOnlyDictionary<string, object> BuildSpanAttributes(
        RunRecord run,
        RunSpan span,
        string? tenantId = null,
        string? feature = null,
        string? controlId = null,
        bool? recordInputsOverride = null,
        bool? recordOutputsOverride = null)
    {
        var inputs = OtelContentGate.ShouldCapture(ShouldRecordInputs, recordInputsOverride);
        var outputs = OtelContentGate.ShouldCapture(ShouldRecordOutputs, recordOutputsOverride);
        var attrs = new SortedDictionary<string, object>(StringComparer.Ordinal);
        CopySpanAttributes(span, attrs, inputs, outputs);

        attrs["sf.ai.run.id"] = run.Id;
        if (span.Kind == RunSpanKind.Model)
        {
            AddModelSpanAttributes(attrs, run, span, tenantId, feature, controlId);
        }
        else if (span.Kind == RunSpanKind.Tool)
        {
            attrs[TelemetryNames.OperationName] = "execute_tool";
            if (!string.IsNullOrEmpty(span.ToolName))
                attrs[TelemetryNames.ToolName] = span.ToolName;
            attrs[TelemetryNames.ToolType] = "function";
        }
        if (span.State == RunSpanState.Error)
            attrs["error.type"] = ErrorType(span);

        return attrs;
    }

    // Adds the chat, provider, model, token, run-context and cost attributes of a model span.
    private void AddModelSpanAttributes(SortedDictionary<string, object> attrs, RunRecord run, RunSpan span, string? tenantId, string? feature, string? controlId)
    {
        var provider = span.Provider ?? DefaultProvider;
        var modelId = span.ModelId ?? DefaultModelId;
        var effectiveTenant = tenantId ?? run.TenantId;
        var effectiveFeature = feature ?? Feature;
        var effectiveControl = controlId ?? ControlId;

        attrs[TelemetryNames.OperationName] = "chat";
        if (!string.IsNullOrEmpty(provider))
            attrs[TelemetryNames.ProviderName] = provider;
        if (!string.IsNullOrEmpty(modelId))
            attrs[TelemetryNames.RequestModel] = modelId;
        if (span.TokenCounts is not null)
        {
            attrs[TelemetryNames.UsageInputTokens] = span.TokenCounts.Input;
            attrs[TelemetryNames.UsageOutputTokens] = span.TokenCounts.Output;
        }

        if (!string.IsNullOrEmpty(run.ThreadId))
            attrs["sf.ai.thread.id"] = run.ThreadId;
        if (!string.IsNullOrEmpty(effectiveTenant))
            attrs["sf.ai.tenant.id"] = effectiveTenant;
        if (!string.IsNullOrEmpty(run.Scope))
            attrs["sf.ai.scope"] = run.Scope;
        if (!string.IsNullOrEmpty(effectiveControl))
            attrs["sf.ai.control.id"] = effectiveControl;
        if (!string.IsNullOrEmpty(effectiveFeature))
            attrs["sf.ai.feature"] = effectiveFeature;

        var cost = ComputeEstimatedCostUsd(modelId, span.TokenCounts);
        if (cost.HasValue)
            attrs["sf.ai.cost.estimated_usd"] = (double)cost.Value;
    }

    // Copies the span's own attributes: no user ids, content only when on, masked if Redact.
    private void CopySpanAttributes(RunSpan span, SortedDictionary<string, object> attrs, bool inputs, bool outputs)
    {
        if (span.Attributes is not null)
        {
            foreach (var (k, v) in span.Attributes)
            {
                // Never emit a user_id tag on OTel spans.
                if (string.Equals(k, "user_id", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(k, "user.id", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(k, "sf.ai.user.id", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(k, "syncfusion.ai.user_id", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                var isInput = k is TelemetryNames.SystemInstructions or TelemetryNames.InputMessages or TelemetryNames.ToolCallArguments;
                var isContent = isInput || k is TelemetryNames.OutputMessages or TelemetryNames.ToolCallResult;
                if (isContent && !(isInput ? inputs : outputs))
                {
                    continue;
                }
                if (isContent)
                {
                    WarnContentOnce();
                    attrs[k] = ShouldRedact ? PiiDetectors.Redact(v) : v;
                    if (ShouldRedact) attrs["sf.ai.trace_redacted"] = "true";
                    continue;
                }
                attrs[k] = ShouldRedact ? PiiDetectors.Redact(v) : v;
            }
        }
    }

    // The label of a failed span: its error code, else tool_error for a tool, else _OTHER.
    private static string ErrorType(RunSpan span)
    {
        if (span.Attributes is not null)
        {
            if (span.Attributes.TryGetValue("sf.ai.error.code", out var code)) return code;
            if (span.Attributes.TryGetValue("error.type", out var type)) return type;
        }
        return span.Kind == RunSpanKind.Tool ? "tool_error" : "_OTHER";
    }

    private static string SpanName(RunSpan span, string? modelId) => span.Kind switch
    {
        RunSpanKind.Model => string.IsNullOrEmpty(modelId) ? "chat" : $"chat {modelId}",
        RunSpanKind.Tool => string.IsNullOrEmpty(span.ToolName) ? "execute_tool" : $"execute_tool {span.ToolName}",
        _ => $"sf.ai.{JsonSerializer.Serialize(span.Kind, JsonWireFormat.Options).Trim('"')}",
    };

    /// <summary>Exports the spans of a run.</summary>
    /// <param name="run">The run.</param>
    /// <param name="tenantId">The tenant, or <c>null</c>.</param>
    /// <param name="feature">The feature name, or <c>null</c>.</param>
    /// <param name="controlId">The control, or <c>null</c>.</param>
    /// <param name="contentOverride">Only its <c>ShouldRecordInputs</c> and
    /// <c>ShouldRecordOutputs</c> are read: they decide for this call whether input and output
    /// content is exported. A <c>null</c> value, or a <c>null</c>
    /// <paramref name="contentOverride"/>, uses the exporter's setting.</param>
    /// <returns>The exported spans.</returns>
    /// <seealso cref="SfOtelExporterOptions"/>
    public IReadOnlyList<OtelExportedSpan> ExportRun(
        RunRecord run,
        string? tenantId = null,
        string? feature = null,
        string? controlId = null,
        SfOtelExporterOptions? contentOverride = null)
    {
        var recordInputs = contentOverride?.ShouldRecordInputs;
        var recordOutputs = contentOverride?.ShouldRecordOutputs;
        var batch = new List<OtelExportedSpan>();
        var runStart = DateTimeOffset.TryParse(run.StartedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed) ? parsed : DateTimeOffset.UtcNow;
        // StartMs is a time; the start ordinal is not. A span without StartMs follows the previous
        // one.
        var cursor = 0d;
        foreach (var span in run.Spans)
        {
            var attrs = BuildSpanAttributes(run, span, tenantId, feature, controlId, recordInputs, recordOutputs);
            var offset = span.StartMs ?? cursor;
            var start = runStart.AddMilliseconds(offset);
            var end = start.AddMilliseconds(span.DurationMs ?? 0);
            cursor = offset + (span.DurationMs ?? 0);
            batch.Add(new OtelExportedSpan(SpanName(span, span.ModelId ?? DefaultModelId), span.Kind, span.State, attrs, start, end));
        }

        if (ActivitySource is not null)
            EmitActivities(ActivitySource, run, batch, runStart, tenantId, feature);
        return batch;
    }

    // Starts the run activity and one child activity per exported span on the activity source.
    private void EmitActivities(ActivitySource activitySource, RunRecord run, List<OtelExportedSpan> batch, DateTimeOffset runStart, string? tenantId, string? feature)
    {
        var runEnd = batch.Count == 0 ? runStart : batch.Max(s => s.EndTime);
        var runTags = new List<KeyValuePair<string, object?>>
        {
            new(TelemetryNames.OperationName, "invoke_agent"),
            new("sf.ai.run.id", run.Id),
            new("sf.ai.run.status", JsonSerializer.Serialize(run.Status, JsonWireFormat.Options).Trim('"')),
        };
        var effectiveTenant = tenantId ?? run.TenantId;
        var effectiveFeature = feature ?? Feature;
        if (!string.IsNullOrEmpty(effectiveTenant)) runTags.Add(new("sf.ai.tenant.id", effectiveTenant));
        if (!string.IsNullOrEmpty(effectiveFeature)) runTags.Add(new("sf.ai.feature", effectiveFeature));
        if (run.FailureReason is { } reason) runTags.Add(new("sf.ai.failure_reason", JsonSerializer.Serialize(reason, JsonWireFormat.Options).Trim('"')));
        using var runActivity = activitySource.StartActivity("sf.ai.run", ActivityKind.Internal, default(ActivityContext), runTags, null, runStart);
        var parent = runActivity?.Context ?? default;
        foreach (var item in batch)
        {
            using var activity = activitySource.StartActivity(item.Name, ActivityKind.Internal, parent, item.Attributes.Select(a => new KeyValuePair<string, object?>(a.Key, a.Value)), null, item.StartTime);
            if (activity is null) continue;
            if (item.State == RunSpanState.Error)
                activity.SetStatus(ActivityStatusCode.Error);
            activity.SetEndTime(item.EndTime.UtcDateTime);
        }
        if (runActivity is not null)
        {
            if (run.Status == RunStatus.Failed) runActivity.SetStatus(ActivityStatusCode.Error);
            runActivity.SetEndTime(runEnd.UtcDateTime);
        }
    }
}
