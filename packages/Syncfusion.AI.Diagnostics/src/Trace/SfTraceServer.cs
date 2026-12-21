using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

// ============================================================================
// Read-only local trace MCP server over IAgentOpsStore
// ============================================================================

/// <summary>
/// An MCP server that lets a developer's tools, such as a coding assistant, inspect saved runs on
/// the local machine.
/// </summary>
/// <remarks>
/// By default, runs are redacted before they are shown. The server only reads data and sends
/// nothing out.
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
/// var server = new SfTraceServer([run]);
/// var text = server.InvokeTool("traces_list_runs", """{"status":"completed"}""");
/// Console.WriteLine(text.Contains(run.Id)); // True
/// </code>
/// </example>
/// <seealso cref="EvalScoreResult"/>
public sealed class SfTraceServer
{
    /// <summary>
    /// The tool names: <c>traces_list_runs</c>, <c>traces_get_run_detail</c>,
    /// <c>traces_get_context_report</c> and <c>traces_summarize_cost_and_failures</c>.
    /// </summary>
    /// <seealso cref="SfTraceServer"/>
    public static readonly IReadOnlyList<string> ToolNames =
    [
        "traces_list_runs",
        "traces_get_run_detail",
        "traces_get_context_report",
        "traces_summarize_cost_and_failures",
    ];

    private static readonly Regex DefaultPiiEmailRegex = new(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b", RegexOptions.Compiled);
    private static readonly Regex DefaultPiiSsnRegex = new(@"\b\d{3}-\d{2}-\d{4}\b", RegexOptions.Compiled);
    private static readonly Regex DefaultSecretRegex = new(@"\b(?:sk-[A-Za-z0-9_-]{12,}|Bearer\s+[A-Za-z0-9._-]+)\b", RegexOptions.Compiled);

    private readonly Dictionary<string, RunRecord> _runs = new(StringComparer.Ordinal);
    private readonly Func<RunRecord, RunRecord>? _redactor;
    private readonly bool _enforceRedaction;

    /// <summary>
    /// Creates the server.
    /// </summary>
    /// <param name="runs">
    /// The runs to start with. More can be added with <see cref="RegisterRun"/>.
    /// </param>
    /// <param name="settings">
    /// The redactor and whether redaction is enforced, or <c>null</c> for the defaults.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="runs"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="EvalScoreResult"/>
    /// <seealso cref="SfTraceServerOptions"/>
    public SfTraceServer(IEnumerable<RunRecord> runs, SfTraceServerOptions? settings = null)
    {
        ArgumentNullException.ThrowIfNull(runs);
        _redactor = settings?.Redactor;
        _enforceRedaction = settings?.ShouldEnforceRedaction ?? true;
        foreach (var run in runs)
            RegisterRun(run);
    }

    /// <summary>
    /// Adds a run.
    /// </summary>
    /// <param name="run">
    /// The run.
    /// </param>
    /// <seealso cref="SfTraceServer"/>
    public void RegisterRun(RunRecord run)
    {
        ArgumentNullException.ThrowIfNull(run);
        _runs[run.Id] = run;
    }

    /// <summary>
    /// Gets the declarations of the tools.
    /// </summary>
    /// <returns>
    /// The declarations.
    /// </returns>
    /// <seealso cref="SfTraceServer"/>
    public IReadOnlyList<ToolDeclaration> GetToolDeclarations() =>
    [
        new("traces_list_runs", "List stored runs in the local trace store (read-only).", "{\"type\":\"object\",\"properties\":{\"status\":{\"type\":\"string\"}}}"),
        new("traces_get_run_detail", "Get redacted detail for a single run ID.", "{\"type\":\"object\",\"required\":[\"runId\"],\"properties\":{\"runId\":{\"type\":\"string\"}}}"),
        new("traces_get_context_report", "Get the ContextReport for a run ID.", "{\"type\":\"object\",\"required\":[\"runId\"],\"properties\":{\"runId\":{\"type\":\"string\"}}}"),
        new("traces_summarize_cost_and_failures", "Summarize total estimated USD cost and failure reasons across runs.", "{\"type\":\"object\"}"),
    ];

    /// <summary>
    /// Runs a tool.
    /// </summary>
    /// <param name="toolName">
    /// The tool name. See <see cref="ToolNames"/>.
    /// </param>
    /// <param name="argumentsJson">
    /// The arguments as JSON. The default is an empty object.
    /// </param>
    /// <returns>
    /// The result as JSON.
    /// </returns>
    /// <seealso cref="SfTraceServer"/>
    public string InvokeTool(string toolName, string argumentsJson = "{}")
    {
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson);
        var args = doc.RootElement;
        return toolName switch
        {
            "traces_list_runs" => JsonSerializer.Serialize(ListRuns(args), JsonWireFormat.Options),
            "traces_get_run_detail" => JsonSerializer.Serialize(GetRunDetail(args.GetProperty("runId").GetString()!), JsonWireFormat.Options),
            "traces_get_context_report" => JsonSerializer.Serialize(GetContextReport(args.GetProperty("runId").GetString()!), JsonWireFormat.Options),
            "traces_summarize_cost_and_failures" => JsonSerializer.Serialize(SummarizeCostAndFailures(), JsonWireFormat.Options),
            _ => throw new InvalidOperationException($"Unsupported trace MCP tool '{toolName}'. SfTraceServer is strictly read-only."),
        };
    }

    private IReadOnlyList<object> ListRuns(JsonElement args)
    {
        var statusFilter = args.TryGetProperty("status", out var s) ? s.GetString() : null;
        return _runs.Values
            .Select(SanitizeRun)
            .Where(r => string.IsNullOrEmpty(statusFilter) || string.Equals(r.Status.ToString(), statusFilter, StringComparison.OrdinalIgnoreCase))
            .Select(r => (object)new
            {
                id = r.Id,
                status = r.Status,
                startedAt = r.StartedAt,
                threadId = r.ThreadId,
                scope = r.Scope,
                failureReason = r.FailureReason,
                outcome = r.Outcome,
            })
            .ToList();
    }

    private RunRecord? GetRunDetail(string runId) =>
        _runs.TryGetValue(runId, out var run) ? SanitizeRun(run) : null;

    private ContextReport? GetContextReport(string runId) =>
        _runs.TryGetValue(runId, out var run) ? SanitizeRun(run).ContextReport : null;

    private object SummarizeCostAndFailures()
    {
        decimal totalCost = 0m;
        var failuresByReason = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var rawRun in _runs.Values)
        {
            var run = SanitizeRun(rawRun);
            if (run.Status == RunStatus.Failed)
            {
                var key = run.FailureReason?.ToString() ?? "unknown";
                failuresByReason[key] = failuresByReason.GetValueOrDefault(key) + 1;
            }
            foreach (var span in run.Spans)
            {
                if (span.Attributes is not null
                    && span.Attributes.TryGetValue("sf.ai.cost.estimated_usd", out var costStr)
                    && decimal.TryParse(costStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedCost))
                {
                    totalCost += parsedCost;
                }
            }
        }
        return new
        {
            totalRuns = _runs.Count,
            totalEstimatedCostUsd = totalCost.ToString("0.########", CultureInfo.InvariantCulture),
            failuresByReason,
        };
    }

    private RunRecord SanitizeRun(RunRecord run)
    {
        if (!_enforceRedaction)
            return run;
        if (run.Attributes is not null
            && run.Attributes.TryGetValue("sf.ai.trace_redacted", out var already)
            && already == "true")
        {
            return run;
        }
        if (_redactor is not null)
            return _redactor(run);

        static string Scrub(string? text)
        {
            if (string.IsNullOrEmpty(text)) return text ?? "";
            var s = DefaultSecretRegex.Replace(text, "[REDACTED:SECRET]");
            s = DefaultPiiEmailRegex.Replace(s, "[REDACTED:EMAIL]");
            s = DefaultPiiSsnRegex.Replace(s, "[REDACTED:PII]");
            return s;
        }

        var messages = run.Messages.Select(m => m with { Text = m.Text is null ? null : Scrub(m.Text) }).ToList();
        var attrs = new Dictionary<string, string>(run.Attributes ?? new Dictionary<string, string>(), StringComparer.Ordinal)
        {
            ["sf.ai.trace_redacted"] = "true",
        };
        return run with
        {
            Messages = new JsonValueList<RunMessage>(messages),
            Attributes = attrs,
        };
    }
}
