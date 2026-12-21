using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Globalization;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Turns the events of a run into live spans and metrics. <see cref="SfRunner"/> creates one when
/// it is given <see cref="TelemetryOptions"/>.
/// </summary>
internal sealed class RunTelemetry
{
    private static readonly Lazy<ActivitySource> SharedSource = new(() => new ActivitySource(TelemetryNames.SourceName));
    private static readonly Lazy<Instruments> SharedInstruments = new(() => new Instruments(new Meter(TelemetryNames.SourceName)));

    private readonly ActivitySource _source;
    private readonly Instruments _instruments;
    private readonly bool _recordInputs;
    private readonly bool _recordOutputs;
    private int _warned;
    private readonly Action<string> _warn;
    private readonly bool _redact;
    private readonly string? _feature;
    private readonly Dictionary<string, ModelPricingTable> _prices = new(StringComparer.OrdinalIgnoreCase);
    private readonly Func<long> _nowMs;
    private readonly ConcurrentDictionary<string, ActiveRun> _runs = new(StringComparer.Ordinal);

    public RunTelemetry(TelemetryOptions options, Func<long> nowMs)
    {
        _source = options.ActivitySource ?? SharedSource.Value;
        _instruments = options.Meter is { } meter ? new Instruments(meter) : SharedInstruments.Value;
        _recordInputs = options.ShouldRecordInputs;
        _recordOutputs = options.ShouldRecordOutputs;
        _redact = options.ShouldRedact;
        _feature = options.Feature;
        _nowMs = nowMs;
        _warn = options.WarningHandler ?? Console.Error.WriteLine;
        foreach (var rate in options.PricingTables ?? [])
            _prices[rate.ModelId] = rate;
        if (_recordInputs || _recordOutputs) WarnOnce();
    }

    private void WarnOnce()
    {
        if (Interlocked.Exchange(ref _warned, 1) != 0) return;
        _warn(_redact
            ? "Syncfusion AI telemetry: ShouldRecordInputs or ShouldRecordOutputs is on. Prompts, answers and tool data are exported to your listener with private data masked. Do not enable it in production without a retention policy."
            : "Syncfusion AI telemetry: ShouldRecordInputs or ShouldRecordOutputs is on and Redact is off. Prompts, answers and tool data are exported to your listener unmasked. Do not enable it in production.");
    }

    public void ProxyRefused(string reason) =>
        Guard(() => _instruments.ProxyRefusals.Add(1, new KeyValuePair<string, object?>(TelemetryNames.ProxyReason, reason)));

    public void RunStarted(string runId, string? tenantId) => Guard(() =>
    {
        var tags = new List<KeyValuePair<string, object?>>
        {
            new(TelemetryNames.OperationName, "invoke_agent"),
            new(TelemetryNames.RunId, runId),
        };
        if (!string.IsNullOrEmpty(tenantId)) tags.Add(new(TelemetryNames.TenantId, tenantId));
        if (!string.IsNullOrEmpty(_feature)) tags.Add(new(TelemetryNames.Feature, _feature));
        _runs[runId] = new ActiveRun(StartActivity(TelemetryNames.RunSpan, ActivityKind.Internal, default, tags), _nowMs(), tenantId);
    });

    public void RunEnded(RunRecord record)
    {
        if (!_runs.TryRemove(record.Id, out var active)) return;
        Guard(() =>
        {
            var status = record.Status.ToString().ToLowerInvariant();
            var activity = active.Activity;
            activity?.SetTag(TelemetryNames.RunStatus, status);
            if (record.FailureReason is { } reason)
                activity?.SetTag(TelemetryNames.RunFailureKind, Wire(reason));
            if (record.Status == RunStatus.Failed)
                activity?.SetStatus(ActivityStatusCode.Error, record.FailureReason is { } r ? Wire(r) : "failed");
            Release(activity);
            var statusTag = new KeyValuePair<string, object?>(TelemetryNames.RunStatus, status);
            _instruments.Runs.Add(1, statusTag);
            _instruments.RunDuration.Record(Math.Max(0, _nowMs() - active.StartedMs) / 1000.0, statusTag);
            if (record.Status == RunStatus.Failed)
            {
                var coded = record.Spans.Select(span => span.Attributes is not null && span.Attributes.TryGetValue(TelemetryNames.ErrorCode, out var code) ? code : null).FirstOrDefault(code => code is not null);
                _instruments.Errors.Add(1, new KeyValuePair<string, object?>(TelemetryNames.ErrorCode, coded ?? (record.FailureReason is { } f ? Wire(f) : "unknown")));
            }
            foreach (var finding in record.GuardrailFindings ?? [])
            {
                _instruments.GuardrailFindings.Add(1,
                    new KeyValuePair<string, object?>(TelemetryNames.GuardrailCategory, JsonSerializer.Serialize(finding.Category, JsonWireFormat.Options).Trim('"')),
                    new KeyValuePair<string, object?>(TelemetryNames.GuardrailActionKind, finding.ActionTaken.ToString()));
            }
        });
    }

    public ChatAttempt StartChat(string runId, string? provider, string? model, int attempt, IReadOnlyList<RunMessage> messages, bool? recordInputs = null, bool? recordOutputs = null)
    {
        var inputs = recordInputs ?? _recordInputs;
        var outputs = recordOutputs ?? _recordOutputs;
        if (inputs || outputs) WarnOnce();
        _runs.TryGetValue(runId, out var active);
        var startedMs = _nowMs();
        Activity? activity = null;
        Guard(() =>
        {
            var tags = new List<KeyValuePair<string, object?>>
            {
                new(TelemetryNames.OperationName, "chat"),
                new(TelemetryNames.RunId, runId),
                new(TelemetryNames.Attempt, attempt),
            };
            if (!string.IsNullOrEmpty(provider)) tags.Add(new(TelemetryNames.ProviderName, provider));
            if (!string.IsNullOrEmpty(model)) tags.Add(new(TelemetryNames.RequestModel, model));
            if (!string.IsNullOrEmpty(active?.TenantId)) tags.Add(new(TelemetryNames.TenantId, active!.TenantId));
            if (!string.IsNullOrEmpty(_feature)) tags.Add(new(TelemetryNames.Feature, _feature));
            activity = StartActivity(string.IsNullOrEmpty(model) ? "chat" : $"chat {model}", ActivityKind.Client, active?.Activity?.Context ?? default, tags);
            if (inputs && activity is not null)
            {
                var json = JsonSerializer.Serialize(messages.Select(m => new { role = m.Role.ToString().ToLowerInvariant(), text = m.Text }));
                activity.SetTag(TelemetryNames.InputMessages, Content(json));
                MarkRedacted(activity);
            }
        });
        return new ChatAttempt(this, active, activity, provider, model, startedMs, outputs);
    }

    public ToolCall StartTool(string runId, string toolName, string callId, string inputJson, bool? recordInputs = null, bool? recordOutputs = null)
    {
        var inputs = recordInputs ?? _recordInputs;
        var outputs = recordOutputs ?? _recordOutputs;
        if (inputs || outputs) WarnOnce();
        _runs.TryGetValue(runId, out var active);
        Activity? activity = null;
        Guard(() =>
        {
            var tags = new List<KeyValuePair<string, object?>>
            {
                new(TelemetryNames.OperationName, "execute_tool"),
                new(TelemetryNames.ToolName, toolName),
                new(TelemetryNames.ToolCallId, callId),
                new(TelemetryNames.ToolType, "function"),
                new(TelemetryNames.RunId, runId),
            };
            activity = StartActivity($"execute_tool {toolName}", ActivityKind.Internal, active?.Activity?.Context ?? default, tags);
            if (inputs && activity is not null)
            {
                activity.SetTag(TelemetryNames.ToolCallArguments, Content(inputJson));
                MarkRedacted(activity);
            }
        });
        return new ToolCall(this, activity, outputs);
    }

    public void ApprovalRequested(string runId, string toolName, string callId)
    {
        if (!_runs.TryGetValue(runId, out var active)) return;
        Guard(() =>
        {
            var tags = new List<KeyValuePair<string, object?>>
            {
                new(TelemetryNames.ToolName, toolName),
                new(TelemetryNames.ToolCallId, callId),
                new(TelemetryNames.RunId, runId),
            };
            active.Approvals[callId] = StartActivity($"{TelemetryNames.ApprovalSpan} {toolName}", ActivityKind.Internal, active.Activity?.Context ?? default, tags);
        });
    }

    public void ApprovalDecided(string runId, string callId, string result)
    {
        if (!_runs.TryGetValue(runId, out var active)) return;
#pragma warning disable CA2000 // Ownership moves to End, which stops and disposes the activity.
        if (!active.Approvals.TryRemove(callId, out var activity) || activity is null) return;
#pragma warning restore CA2000
        Guard(() =>
        {
            activity.SetTag(TelemetryNames.ApprovalResultKind, result);
            Release(activity);
        });
    }

    public GuardrailStageSpan StartGuardrail(string runId, string stage)
    {
        _runs.TryGetValue(runId, out var active);
        Activity? activity = null;
        Guard(() => activity = StartActivity(TelemetryNames.GuardrailSpan, ActivityKind.Internal, active?.Activity?.Context ?? default,
        [
            new(TelemetryNames.RunId, runId),
            new(TelemetryNames.GuardrailStage, stage),
        ]));
        return new GuardrailStageSpan(activity);
    }

    /// <summary>
    /// Starts an activity under a parent without leaving it as <see cref="Activity.Current"/>, so a
    /// run never changes the caller's ambient activity.
    /// </summary>
    private Activity? StartActivity(string name, ActivityKind kind, ActivityContext parent, IEnumerable<KeyValuePair<string, object?>> tags)
    {
        var previous = Activity.Current;
        try
        {
            return _source.StartActivity(name, kind, parent, tags);
        }
        finally
        {
            Activity.Current = previous;
        }
    }

    private string Content(string text) => _redact ? PiiDetectors.Redact(text) : text;

    private void MarkRedacted(Activity activity)
    {
        if (_redact) activity.SetTag(TelemetryNames.TraceRedacted, "true");
    }

    private decimal? Cost(string? model, ModelTokenCounts? tokens)
    {
        if (string.IsNullOrEmpty(model) || tokens is null || !_prices.TryGetValue(model, out var price)) return null;
        return price.EstimateCostUsd(tokens);
    }

    /// <summary>
    /// The label for the <c>error.type</c> of a failed attempt: its coded value, else its HTTP
    /// status, else its type name.
    /// </summary>
    public static string ErrorType(Exception error)
    {
        if (error is AIException coded) return coded.Code;
        if (error is HttpRequestException { StatusCode: { } status }) return ((int)status).ToString(CultureInfo.InvariantCulture);
        if (error.Data.Contains("StatusCode") && error.Data["StatusCode"] is int code) return code.ToString(CultureInfo.InvariantCulture);
        return error.GetType().Name;
    }

    // Stops an activity and releases it; an activity that nobody listens to is null and needs
    // nothing.
    private static void Release(Activity? activity)
    {
        activity?.Stop();
        activity?.Dispose();
    }

    // The contract's wire name of an enum value, such as model_error.
    private static string Wire(RunFailureKind reason) => JsonSerializer.Serialize(reason, JsonWireFormat.Options).Trim('"');

    // A failing listener or meter must not fail the run.
    private static void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception)
        {
        }
    }

    internal sealed class ActiveRun(Activity? activity, long startedMs, string? tenantId)
    {
        public Activity? Activity { get; } = activity;
        public long StartedMs { get; } = startedMs;
        public string? TenantId { get; } = tenantId;
        public ConcurrentDictionary<string, Activity?> Approvals { get; } = new(StringComparer.Ordinal);
    }

    private sealed class Instruments(Meter meter)
    {
        public Counter<long> Runs { get; } = meter.CreateCounter<long>(TelemetryNames.MetricRuns, "{run}", "Finished runs.");
        public Histogram<double> RunDuration { get; } = meter.CreateHistogram<double>(TelemetryNames.MetricRunDuration, "s", "Run duration.");
        public Histogram<long> TokenUsage { get; } = meter.CreateHistogram<long>(TelemetryNames.MetricTokenUsage, "{token}", "Number of input and output tokens used.");
        public Histogram<double> OperationDuration { get; } = meter.CreateHistogram<double>(TelemetryNames.MetricOperationDuration, "s", "Duration of a model attempt.");
        public Counter<double> Cost { get; } = meter.CreateCounter<double>(TelemetryNames.MetricCost, "USD", "Estimated cost.");
        public Counter<long> Errors { get; } = meter.CreateCounter<long>(TelemetryNames.MetricErrors, "{error}", "Failed runs by error code.");
        public Counter<long> GuardrailFindings { get; } = meter.CreateCounter<long>(TelemetryNames.MetricGuardrailFindings, "{finding}", "Guardrail findings of finished runs.");
        public Counter<long> ProxyRefusals { get; } = meter.CreateCounter<long>(TelemetryNames.MetricProxyRefusals, "{refusal}", "Requests the proxy refused.");
    }

    /// <summary>
    /// A model attempt that is in flight.
    /// </summary>
    internal sealed class ChatAttempt(RunTelemetry owner, ActiveRun? run, Activity? activity, string? provider, string? model, long startedMs, bool recordOutputs)
    {
        public void Finish(string? text, ModelTokenCounts? tokens, string? errorType) => Guard(() =>
        {
            if (tokens is not null)
            {
                activity?.SetTag(TelemetryNames.UsageInputTokens, tokens.Input);
                activity?.SetTag(TelemetryNames.UsageOutputTokens, tokens.Output);
            }
            var cost = owner.Cost(model, tokens);
            if (cost is { } estimated) activity?.SetTag(TelemetryNames.CostEstimatedUsd, (double)estimated);
            if (recordOutputs && !string.IsNullOrEmpty(text) && activity is not null)
                activity.SetTag(TelemetryNames.OutputMessages, owner.Content(JsonSerializer.Serialize(new[] { new { role = "assistant", text } })));
            if (errorType is not null)
            {
                activity?.SetTag(TelemetryNames.ErrorType, errorType);
                activity?.SetStatus(ActivityStatusCode.Error, errorType);
            }
            Release(activity);

            var metric = new TagList { { TelemetryNames.OperationName, "chat" } };
            if (!string.IsNullOrEmpty(provider)) metric.Add(TelemetryNames.ProviderName, provider);
            if (!string.IsNullOrEmpty(model)) metric.Add(TelemetryNames.RequestModel, model);
            var duration = metric;
            if (errorType is not null) duration.Add(TelemetryNames.ErrorType, errorType);
            owner._instruments.OperationDuration.Record(Math.Max(0, owner._nowMs() - startedMs) / 1000.0, duration);
            if (tokens is not null)
            {
                var input = metric;
                input.Add(TelemetryNames.TokenType, "input");
                owner._instruments.TokenUsage.Record(tokens.Input, input);
                var output = metric;
                output.Add(TelemetryNames.TokenType, "output");
                owner._instruments.TokenUsage.Record(tokens.Output, output);
            }
            if (cost is { } value && !string.IsNullOrEmpty(model))
            {
                var costTags = new TagList { { TelemetryNames.RequestModel, model } };
                if (!string.IsNullOrEmpty(run?.TenantId)) costTags.Add(TelemetryNames.TenantId, run!.TenantId);
                if (!string.IsNullOrEmpty(owner._feature)) costTags.Add(TelemetryNames.Feature, owner._feature);
                owner._instruments.Cost.Add((double)value, costTags);
            }
        });
    }

    /// <summary>
    /// A tool call that is in flight.
    /// </summary>
    internal sealed class ToolCall(RunTelemetry owner, Activity? activity, bool recordOutputs)
    {
        private bool _ended;

        public void Finish(string? text, bool failed)
        {
            if (_ended) return;
            _ended = true;
            Guard(() =>
            {
                if (recordOutputs && !string.IsNullOrEmpty(text)) activity?.SetTag(TelemetryNames.ToolCallResult, owner.Content(text));
                if (failed)
                {
                    activity?.SetTag(TelemetryNames.ErrorType, "tool_error");
                    activity?.SetStatus(ActivityStatusCode.Error, "tool_error");
                }
                Release(activity);
            });
        }
    }

    /// <summary>
    /// A guardrail stage that is in flight.
    /// </summary>
    internal sealed class GuardrailStageSpan(Activity? activity)
    {
        public void End(int findings, bool notEvaluated, bool blocked) => Guard(() =>
        {
            activity?.SetTag(TelemetryNames.GuardrailState, notEvaluated ? "not_evaluated" : "evaluated");
            activity?.SetTag(TelemetryNames.GuardrailFindings, findings);
            activity?.SetTag(TelemetryNames.GuardrailBlocked, blocked);
            Release(activity);
        });
    }
}
