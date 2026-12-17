using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Options for <see cref="SfEvalCli.RunCliAsync"/>.
/// </summary>
internal sealed class EvalCliOptions
{
    /// <summary>
    /// The produced and expected runs to score, or <c>null</c>.
    /// </summary>
    internal IEnumerable<(RunRecord Produced, RunRecord Expected)>? Runs { get; init; }

    /// <summary>
    /// Where the output is written. Default: the console.
    /// </summary>
    internal TextWriter? Output { get; init; }

    /// <summary>
    /// Where failures and usage are written. Default: the console's error stream.
    /// </summary>
    internal TextWriter? Error { get; init; }

    /// <summary>
    /// Cleans each run before <c>trace</c> writes it, such as <c>new
    /// SfGuardrails().RedactRunForTraceStore</c> from
    /// <c>Syncfusion.AI.Governance</c>. Without it, <c>trace</c> refuses unless <c>--no-redact</c>
    /// is passed.
    /// </summary>
    internal Func<RunRecord, RunRecord>? Redactor { get; init; }

    /// <summary>
    /// The folder that relative <c>--runs</c> and <c>--out</c> paths start from. Default: the
    /// current directory.
    /// </summary>
    internal string? WorkingDirectory { get; init; }

    /// <summary>
    /// Opens the written trace file. Default: the system browser. Tests pass a recorder so no
    /// browser starts.
    /// </summary>
    internal Func<string, Task>? Open { get; init; }

    /// <summary>
    /// The clock for the trace file's <c>generatedAt</c>. Default:
    /// <see cref="TimeProvider.System"/>.
    /// </summary>
    internal TimeProvider? Time { get; init; }
}
