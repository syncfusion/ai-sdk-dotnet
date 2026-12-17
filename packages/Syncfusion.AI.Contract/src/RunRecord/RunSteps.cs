namespace Syncfusion.AI.Contract;

/// <summary>
/// Derives the steps and the total usage of a run from its record.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var turn = new ModelTurn(Text: "Rome.", TokenCounts: new ModelTokenCounts(12, 3));
/// var runner = new SfRunner(new DelegateProvider { Complete = (messages, tools, ct) =&gt;
/// Task.FromResult(turn) });
/// var run = await runner.RunAsync("Capital of Italy?");
/// var usage = RunSteps.Usage(run);
/// Console.WriteLine($"{usage.InputTokens} {usage.OutputTokens}"); // 12 3
/// Console.WriteLine(RunSteps.From(run).Count); // 1
/// </code>
/// </example>
/// <seealso cref="RunResult"/>
public static class RunSteps
{
    private const string PurposeAttribute = "sf.ai.purpose";
    internal const string WarningAttribute = "sf.ai.warning";

    internal static IEnumerable<string> WarningCodes(IReadOnlyDictionary<string, string>? attributes) =>
        attributes is not null && attributes.TryGetValue(WarningAttribute, out var value)
            ? value.Split(',', StringSplitOptions.RemoveEmptyEntries)
            : [];

    /// <summary>
    /// The tokens of every model span, follow-up and repair calls included, because they are
    /// billed.
    /// </summary>
    /// <param name="record">
    /// The run record.
    /// </param>
    /// <returns>
    /// The summed usage.
    /// </returns>
    /// <seealso cref="RunSteps"/>
    /// <seealso cref="RunUsage"/>
    /// <seealso cref="RunRecord"/>
    public static RunUsage Usage(RunRecord record)
    {
        int input = 0, output = 0;
        int? cached = null, cacheWrite = null, reasoning = null;
        foreach (var span in record.Spans)
        {
            if (span.Kind != RunSpanKind.Model || span.TokenCounts is not { } c) continue;
            input += c.Input;
            output += c.Output;
            if (c.CachedInput is { } a) cached = (cached ?? 0) + a;
            if (c.CacheWriteInput is { } w) cacheWrite = (cacheWrite ?? 0) + w;
            if (c.ReasoningOutput is { } r) reasoning = (reasoning ?? 0) + r;
        }
        return new RunUsage(input, output, input + output, cached, cacheWrite, reasoning);
    }

    /// <summary>
    /// The steps of a run. A step is a model span without <c>sf.ai.purpose</c>; its tool calls are
    /// the tool spans up to the next step.
    /// </summary>
    /// <param name="record">
    /// The run record.
    /// </param>
    /// <param name="toolInputsJson">
    /// Tool call inputs by call id. The record does not store them; without them each input is
    /// <c>{}</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="toolValuesJson">
    /// Raw tool results as JSON by call id. The record does not store them; without them a result
    /// has no <c>ValueJson</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="responses">
    /// The provider responses of the last steps, in order: the last entry belongs to the last step,
    /// and earlier steps have none. Defaults to <c>null</c>.
    /// </param>
    /// <param name="rawUsages">
    /// The provider usage objects of the last steps, in order, when raw usage was on. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <returns>
    /// The steps, in order.
    /// </returns>
    /// <seealso cref="RunSteps"/>
    /// <seealso cref="RunStep"/>
    /// <seealso cref="RunRecord"/>
    public static IReadOnlyList<RunStep> From(RunRecord record, IReadOnlyDictionary<string, string>? toolInputsJson = null, IReadOnlyDictionary<string, string>? toolValuesJson = null, IReadOnlyList<ModelResponseMetadata?>? responses = null, IReadOnlyList<System.Text.Json.Nodes.JsonObject?>? rawUsages = null)
    {
        var steps = CollectSteps(record);
        if (steps.Count == 0) return [];
        var ends = new List<int>();
        var running = 0;
        foreach (var step in steps) ends.Add(running += step.Tools);
        int StepOf(int toolMessagesSeen)
        {
            var found = ends.FindIndex(end => end > toolMessagesSeen);
            return found < 0 ? steps.Count - 1 : found;
        }
        var texts = steps.Select(_ => "").ToArray();
        var calls = steps.Select(_ => new List<RunToolCall>()).ToArray();
        var results = steps.Select(_ => new List<RunToolResult>()).ToArray();
        var seen = 0;
        foreach (var message in record.Messages)
        {
            if (message.Role == RunMessageKind.Tool)
            {
                var index = StepOf(seen);
                var id = message.ToolCallId ?? "";
                calls[index].Add(new RunToolCall(id, message.ToolName ?? "", ValueFor(toolInputsJson, id) ?? "{}"));
                results[index].Add(new RunToolResult(id, message.ToolName ?? "", message.Text ?? "", message.IsFailed, ValueFor(toolValuesJson, id)));
                seen++;
            }
            else if (message.Role == RunMessageKind.Assistant && !message.IsPartial && !string.IsNullOrEmpty(message.Text))
            {
                texts[StepOf(seen)] = message.Text;
            }
        }
        return BuildSteps(steps, texts, calls, results, responses, rawUsages);
    }

    private static List<(RunSpan Span, int Tools, SortedSet<string> Warnings)> CollectSteps(RunRecord record)
    {
        var steps = new List<(RunSpan Span, int Tools, SortedSet<string> Warnings)>();
        foreach (var span in record.Spans)
        {
            if (span.Kind == RunSpanKind.Model && span.Attributes?.ContainsKey(PurposeAttribute) != true) steps.Add((span, 0, new SortedSet<string>(WarningCodes(span.Attributes), StringComparer.Ordinal)));
            else if (span.Kind == RunSpanKind.Tool && steps.Count > 0)
            {
                steps[^1].Warnings.UnionWith(WarningCodes(span.Attributes));
                steps[^1] = (steps[^1].Span, steps[^1].Tools + 1, steps[^1].Warnings);
            }
        }
        return steps;
    }

    private static string? ValueFor(IReadOnlyDictionary<string, string>? json, string id) =>
        json is not null && json.TryGetValue(id, out var value) ? value : null;

    private static List<RunStep> BuildSteps(
        List<(RunSpan Span, int Tools, SortedSet<string> Warnings)> steps,
        string[] texts,
        List<RunToolCall>[] calls,
        List<RunToolResult>[] results,
        IReadOnlyList<ModelResponseMetadata?>? responses,
        IReadOnlyList<System.Text.Json.Nodes.JsonObject?>? rawUsages)
    {
        var output = new List<RunStep>();
        var firstResponse = steps.Count - (responses?.Count ?? 0);
        var firstRaw = steps.Count - (rawUsages?.Count ?? 0);
        for (var i = 0; i < steps.Count; i++)
        {
            var span = steps[i].Span;
            var counts = span.TokenCounts;
            var usage = counts is null
                ? new RunUsage(0, 0, 0)
                : new RunUsage(counts.Input, counts.Output, counts.Input + counts.Output, counts.CachedInput, counts.CacheWriteInput, counts.ReasoningOutput);
            if (rawUsages is not null && i >= firstRaw && rawUsages[i - firstRaw] is { } raw) usage = usage with { Raw = raw };
            output.Add(new RunStep(i, texts[i], calls[i], results[i], usage, span.FinishReason, span.Provider, span.ModelId, steps[i].Warnings.ToList())
            {
                Response = responses is not null && i >= firstResponse ? responses[i - firstResponse] : null,
            });
        }
        return output;
    }
}
