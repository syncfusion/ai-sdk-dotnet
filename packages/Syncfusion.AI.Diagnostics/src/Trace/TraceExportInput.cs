using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// One input file: its name relative to the <c>--runs</c> path, with <c>/</c> separators, and its
/// text.
/// </summary>
/// <param name="File">
/// The file name.
/// </param>
/// <param name="Content">
/// The file's text: one run record or an array of them.
/// </param>
/// <seealso cref="TraceExport"/>
public sealed record TraceExportInput(string File, string Content);
