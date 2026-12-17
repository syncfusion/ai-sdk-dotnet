// The trace export (trace-export.schema.json): valid run records, redacted, inlined into
// the shared viewer
// template. Both stacks write the same file except for generatedAt; matches buildTraceExport in
// @syncfusion/ai-eval.
using System.Globalization;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Builds the trace export and writes it into the shared trace viewer.
/// </summary>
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
/// var json = System.Text.Json.JsonSerializer.Serialize(run, JsonWireFormat.Options);
/// var result = TraceExport.Build(
///     [new TraceExportInput("runs/run-1.json", json)], TraceExportRedaction.None);
/// Console.WriteLine(result.Document.Runs.Count); // 1
/// </code>
/// </example>
/// <seealso cref="TraceExportResult"/>
public static class TraceExport
{
    /// <summary>
    /// The placeholder the viewer template holds once; the export document replaces it.
    /// </summary>
    internal const string DataPlaceholder = "/*__SF_AI_TRACE_DATA__*/";

    private static readonly Lazy<string> Template = new(() =>
    {
        using var stream = typeof(TraceExport).Assembly.GetManifestResourceStream("Syncfusion.AI.Diagnostics.trace-viewer.html")
            ?? throw new InvalidOperationException("trace-viewer.html is not embedded in Syncfusion.AI.Diagnostics.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    /// <summary>
    /// The shared viewer template from <c>contract/hub-shared/trace-viewer/trace-viewer.html</c>.
    /// </summary>
    /// <seealso cref="TraceExport"/>
    public static string ViewerTemplate => Template.Value;

    /// <summary>
    /// Builds the trace export document from run record files. Files are read in ordinal name
    /// order; a file holds one
    /// record or an array of records. A file with a record that is not a valid <c>RunRecord</c> is
    /// listed in
    /// <see cref="TraceExportDocument.Skipped"/>, and its valid records are still exported.
    /// </summary>
    /// <param name="inputs">
    /// The files.
    /// </param>
    /// <param name="redaction">
    /// How each run is cleaned: <see cref="TraceExportRedaction.With"/> a redactor, or
    /// <see cref="TraceExportRedaction.None"/>.
    /// </param>
    /// <param name="now">
    /// The time written as <see cref="TraceExportDocument.GeneratedAt"/>, or <c>null</c> for now.
    /// </param>
    /// <returns>
    /// The document and the skip reasons.
    /// </returns>
    /// <example>
    /// <code>
    /// var pipeline = new SfGuardrails();
    /// var result = TraceExport.Build([new("run-1.json", text)],
    ///     TraceExportRedaction.With(pipeline.RedactRunForTraceStore));
    /// </code>
    /// </example>
    /// <seealso cref="TraceExport"/>
    /// <seealso cref="TraceExportResult"/>
    /// <seealso cref="TraceExportInput"/>
    public static TraceExportResult Build(IEnumerable<TraceExportInput> inputs, TraceExportRedaction redaction, DateTimeOffset? now = null)
    {
        ArgumentNullException.ThrowIfNull(redaction);
        var runs = new List<RunRecord>();
        var reasons = new List<TraceExportSkipReason>();
        // Ordinal (code unit) order, as the schema requires.
        foreach (var input in inputs.OrderBy(i => i.File, StringComparer.Ordinal))
        {
            JsonElement parsed;
            try
            {
                using var document = JsonDocument.Parse(input.Content);
                parsed = document.RootElement.Clone();
            }
            catch (JsonException)
            {
                reasons.Add(new TraceExportSkipReason(input.File, "not valid JSON"));
                continue;
            }
            var problems = new List<string>();
            foreach (var value in parsed.ValueKind == JsonValueKind.Array ? parsed.EnumerateArray().ToList() : [parsed])
            {
                var found = RunRecordValidator.GetProblems(value);
                if (found.Count > 0)
                {
                    problems.AddRange(found);
                    continue;
                }
                RunRecord run;
                try
                {
                    run = value.Deserialize<RunRecord>(JsonWireFormat.Options)!;
                }
                catch (JsonException ex)
                {
                    // Valid under the schema but not loadable by this SDK version; the message
                    // names the path only.
                    problems.Add($"does not load as a RunRecord at {ex.Path}");
                    continue;
                }
                runs.Add(redaction.Redact is null ? run : redaction.Redact(run));
            }
            if (problems.Count > 0)
                reasons.Add(new TraceExportSkipReason(input.File, $"not a valid run record: {string.Join("; ", problems.Take(3))}"));
        }
        var generatedAt = (now ?? DateTimeOffset.UtcNow).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        var exported = new TraceExportDocument(1, generatedAt, redaction.Redact is not null, runs, reasons.Select(r => new TraceExportSkippedFile(r.File)).ToList());
        return new TraceExportResult(exported, reasons);
    }

    /// <summary>
    /// Writes the export document into the viewer template, as <c>renderTraceViewer</c> in the
    /// contract's
    /// <c>conformance.mjs</c> does: canonical JSON with every <c>&lt;</c> escaped, in place of the
    /// placeholder.
    /// </summary>
    /// <param name="template">
    /// The viewer template, usually <see cref="ViewerTemplate"/>.
    /// </param>
    /// <param name="document">
    /// The export document.
    /// </param>
    /// <returns>
    /// The HTML file's text.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The template does not hold the viewer data placeholder exactly once.
    /// </exception>
    /// <seealso cref="TraceExport"/>
    /// <seealso cref="TraceExportDocument"/>
    public static string RenderViewer(string template, TraceExportDocument document)
    {
        var parts = template.Split(DataPlaceholder);
        if (parts.Length != 2)
            throw new ArgumentException($"the trace viewer template must contain {DataPlaceholder} exactly once", nameof(template));
        return parts[0] + JsonCanonicalizer.Canonicalize(document).Replace("<", "\\u003c", StringComparison.Ordinal) + parts[1];
    }
}
