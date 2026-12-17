using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// What <see cref="TraceExport.Build"/> returns: the document and, for each skipped file, why.
/// </summary>
/// <param name="Document">
/// The export document.
/// </param>
/// <param name="Reasons">
/// Why each skipped file was skipped.
/// </param>
/// <seealso cref="TraceExportDocument"/>
/// <seealso cref="TraceExportSkipReason"/>
/// <seealso cref="TraceExport"/>
public sealed record TraceExportResult(TraceExportDocument Document, IReadOnlyList<TraceExportSkipReason> Reasons);
