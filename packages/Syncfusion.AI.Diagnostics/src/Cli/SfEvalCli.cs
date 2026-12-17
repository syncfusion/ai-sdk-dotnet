using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// The command line tool that scores runs.
/// </summary>
internal static class SfEvalCli
{
    /// <summary>
    /// The command name: <c>syncfusion-ai-eval</c>.
    /// </summary>
    internal const string CommandName = "syncfusion-ai-eval";

    /// <summary>
    /// Runs the command.
    /// </summary>
    /// <param name="args">
    /// The command line arguments.
    /// </param>
    /// <param name="runs">
    /// The produced and expected runs to score, or <c>null</c>.
    /// </param>
    /// <param name="output">
    /// Where the output is written, or <c>null</c> for the console.
    /// </param>
    /// <returns>
    /// The exit code. It is 0 when every run passed, 1 when one failed, and 2 for an unknown pack
    /// name.
    /// </returns>
    internal static int RunCli(IReadOnlyList<string> args, IEnumerable<(RunRecord Produced, RunRecord Expected)>? runs = null, TextWriter? output = null)
    {
        UsageTelemetry.Track(UsageTelemetry.EvalReplay);
        var writer = output ?? Console.Out;
        var packName = "all";
        for (var i = 0; i < args.Count; i++)
        {
            if (args[i] == "--pack" && i + 1 < args.Count)
                packName = args[++i];
        }

        IReadOnlyList<IEvalScorer> scorers;
        try
        {
            scorers = EvalPacks.GetPack(packName);
        }
        catch (ArgumentException)
        {
            writer.WriteLine($"{AIErrorCodes.EvalPackUnknown}: unknown pack '{packName}'. Valid packs: {string.Join(", ", EvalPacks.PackNames)}.");
            return 2;
        }
        var dataset = (runs ?? []).ToList();
        var passedCount = 0;
        var failedCount = 0;

        foreach (var (produced, expected) in dataset)
        {
            var ctx = new EvalScorerContext(ExpectedRun: expected);
            var scores = scorers.Select(s => s.Score(produced, ctx)).ToList();
            if (scores.All(s => s.HasPassed))
            {
                passedCount++;
            }
            else
            {
                failedCount++;
                foreach (var fail in scores.Where(s => !s.HasPassed))
                    writer.WriteLine($"FAIL {produced.Id} [{fail.ScorerId}]: {fail.Reason}");
            }
        }

        writer.WriteLine($"{CommandName} ({packName}): passed={passedCount} failed={failedCount} total={dataset.Count}");
        return failedCount == 0 ? 0 : 1;
    }

    private static readonly string[] Usage =
    [
        $"Usage: {CommandName} trace --runs <file|dir> [--out trace.html] [--no-open] [--no-redact]",
    ];

    /// <summary>
    /// Runs the command and returns its exit code. <c>trace</c> writes the run records under
    /// <c>--runs</c> into one
    /// offline HTML file, redacted with <see cref="EvalCliOptions.Redactor"/> unless
    /// <c>--no-redact</c> is
    /// passed, and opens it unless <c>--no-open</c> is passed. Other arguments score
    /// <see cref="EvalCliOptions.Runs"/>
    /// as <see cref="RunCli"/> does, and exit 1 when there are no runs, because a gate that scored
    /// nothing must not pass.
    /// </summary>
    /// <param name="args">
    /// The command line arguments.
    /// </param>
    /// <param name="options">
    /// The runs to score, where output goes and the redactor, or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the command.
    /// </param>
    /// <returns>
    /// The exit code: 0 on success, 1 otherwise.
    /// </returns>
    /// <example>
    /// <code>
    /// return await SfEvalCli.RunCliAsync(["trace", "--runs", "runs", "--no-open"]);
    /// </code>
    /// </example>
    internal static async Task<int> RunCliAsync(
        IReadOnlyList<string> args,
        EvalCliOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        options ??= new EvalCliOptions();
        var writer = options.Output ?? Console.Out;
        var errors = options.Error ?? Console.Error;
        var command = args.Count > 0 ? args[0] : "";
        if (command is "--help" or "help")
        {
            foreach (var line in Usage) writer.WriteLine(line);
            return 0;
        }
        if (command == "trace")
            return await RunTraceAsync(args, options, writer, errors).ConfigureAwait(false);
        List<(RunRecord Produced, RunRecord Expected)> runs = options.Runs?.ToList() ?? [];
        if (runs.Count > 0)
        {
            return RunCli(args, runs, writer);
        }
        errors.WriteLine($"{CommandName}: no runs to evaluate. Pass EvalCliOptions.Runs from code that loads your runs.");
        foreach (var line in Usage) errors.WriteLine(line);
        return 1;
    }

    private static string? FlagValue(IReadOnlyList<string> args, string name)
    {
        for (var i = 1; i < args.Count - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }

    private static async Task<int> RunTraceAsync(IReadOnlyList<string> args, EvalCliOptions options, TextWriter writer, TextWriter errors)
    {
        var cwd = options.WorkingDirectory ?? Directory.GetCurrentDirectory();
        var runsArg = FlagValue(args, "--runs");
        if (runsArg is null)
        {
            errors.WriteLine($"{CommandName} trace: --runs <file|dir> is required.");
            return 1;
        }
        var runsPath = Path.GetFullPath(runsArg, cwd);
        if (!File.Exists(runsPath) && !Directory.Exists(runsPath))
        {
            errors.WriteLine($"{CommandName} trace: {runsArg} does not exist.");
            return 1;
        }
        var noRedact = args.Contains("--no-redact");
        if (!noRedact && options.Redactor is null)
        {
            errors.WriteLine($"{CommandName} trace: redaction needs a redactor. Pass EvalCliOptions.Redactor, such as SfGuardrails.RedactRunForTraceStore from Syncfusion.AI.Governance, or pass --no-redact to export prompts and tool data in full.");
            return 1;
        }
        if (noRedact)
            errors.WriteLine("WARNING: --no-redact: the file contains prompts and tool data in full, including any personal data or keys. Do not share it.");

        var inputs = Directory.Exists(runsPath)
            // Case-sensitive, as the TypeScript command reads: only names ending in .json, in this
            // folder only.
            ? Directory.EnumerateFiles(runsPath).Where(f => f.EndsWith(".json", StringComparison.Ordinal)).Select(f => new TraceExportInput(Path.GetFileName(f), File.ReadAllText(f)))
            : [new TraceExportInput(Path.GetFileName(runsPath), File.ReadAllText(runsPath))];
        var redaction = noRedact ? TraceExportRedaction.None : TraceExportRedaction.With(options.Redactor!);
        var (document, reasons) = TraceExport.Build(inputs.ToList(), redaction, (options.Time ?? TimeProvider.System).GetUtcNow());
        foreach (var reason in reasons)
            errors.WriteLine($"skipped {reason.File}: {reason.Reason}");
        var output = Path.GetFullPath(FlagValue(args, "--out") ?? "trace.html", cwd);
        await File.WriteAllTextAsync(output, TraceExport.RenderViewer(TraceExport.ViewerTemplate, document)).ConfigureAwait(false);
        writer.WriteLine($"trace: wrote {document.Runs.Count} run(s) to {output}{(document.IsRedacted ? "" : " (not redacted)")}");
        if (!args.Contains("--no-open"))
            await TryOpenAsync(options, output, errors).ConfigureAwait(false);
        return 0;
    }

    // Opens the written trace file; a browser that cannot start is reported, not thrown.
    private static async Task TryOpenAsync(EvalCliOptions options, string output, TextWriter errors)
    {
        try
        {
            await (options.Open ?? OpenInBrowserAsync)(output).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            errors.WriteLine($"Could not open a browser; open {output} yourself.");
        }
    }

    private static Task OpenInBrowserAsync(string path)
    {
        using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        return Task.CompletedTask;
    }
}
