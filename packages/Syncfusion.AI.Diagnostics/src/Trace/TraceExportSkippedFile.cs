using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// A file that held a record that is not a valid <c>RunRecord</c>.
/// </summary>
/// <param name="File">
/// The file name.
/// </param>
/// <seealso cref="TraceExportDocument"/>
public sealed record TraceExportSkippedFile(string File);
