using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// The data the trace viewer shows, as <c>trace-export.schema.json</c> defines it.
/// </summary>
/// <param name="SchemaVersion">
/// Always 1.
/// </param>
/// <param name="GeneratedAt">
/// When the file was written, RFC 3339 UTC with milliseconds.
/// </param>
/// <param name="IsRedacted">
/// <c>false</c> only when redaction was turned off.
/// </param>
/// <param name="Runs">
/// The valid runs, in file name order.
/// </param>
/// <param name="Skipped">
/// Files that held a record that is not a valid <c>RunRecord</c>.
/// </param>
/// <seealso cref="TraceExportSkippedFile"/>
/// <seealso cref="TraceExportResult"/>
/// <seealso cref="TraceExport"/>
public sealed record TraceExportDocument(int SchemaVersion, string GeneratedAt, [property: System.Text.Json.Serialization.JsonPropertyName("redacted")] bool IsRedacted, IReadOnlyList<RunRecord> Runs, IReadOnlyList<TraceExportSkippedFile> Skipped);
