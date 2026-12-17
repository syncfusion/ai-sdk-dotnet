using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Why a file was skipped. Names fields, never record values.
/// </summary>
/// <param name="File">
/// The file name.
/// </param>
/// <param name="Reason">
/// Why, such as <c>not valid JSON</c>.
/// </param>
/// <seealso cref="TraceExportResult"/>
public sealed record TraceExportSkipReason(string File, string Reason);
