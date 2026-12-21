using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// How <see cref="TraceExport.Build"/> cleans each run. There is no default: pass
/// <see cref="With"/> a redactor, such as
/// <c>SfGuardrails.RedactRunForTraceStore</c>, or <see cref="None"/>, so an unredacted file is
/// always a deliberate choice.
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
/// // Redact every run before it is written.
/// var redaction = TraceExportRedaction.With(r =&gt; r with { Messages = [] });
/// var json = System.Text.Json.JsonSerializer.Serialize(run, JsonWireFormat.Options);
/// var result = TraceExport.Build([new TraceExportInput("run-1.json", json)], redaction);
/// Console.WriteLine(result.Document.Runs[0].Messages.Count); // 0
/// </code>
/// </example>
/// <seealso cref="TraceExport"/>
public sealed class TraceExportRedaction
{
    private TraceExportRedaction(Func<RunRecord, RunRecord>? redact) => Redact = redact;

    /// <summary>
    /// Exports prompts and tool data in full. The file then holds any personal data or keys the
    /// runs hold.
    /// </summary>
    /// <seealso cref="TraceExportRedaction"/>
    public static TraceExportRedaction None { get; } = new(null);

    /// <summary>
    /// Cleans each run with <paramref name="redact"/> before it is written.
    /// </summary>
    /// <param name="redact">
    /// The redactor, such as <c>new SfGuardrails().RedactRunForTraceStore</c>.
    /// </param>
    /// <returns>
    /// The redaction choice.
    /// </returns>
    /// <seealso cref="TraceExportRedaction"/>
    public static TraceExportRedaction With(Func<RunRecord, RunRecord> redact)
    {
        ArgumentNullException.ThrowIfNull(redact);
        return new(redact);
    }

    internal Func<RunRecord, RunRecord>? Redact { get; }
}
