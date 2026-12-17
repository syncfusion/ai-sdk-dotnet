using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Scores a share of the runs that have finished in production, to watch quality.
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
/// var scorer = new OnlineQualityScorer(sampleRate: 1.0, scorers: [new RunStatusSpanScorer()]);
/// var report = await scorer.EnqueueCompletedRunAsync(run);
/// Console.WriteLine(report?.HasPassed); // True
/// </code>
/// </example>
/// <seealso cref="TraceExportRedaction"/>
public sealed class OnlineQualityScorer
{
    private readonly double _sampleRate;
    private readonly IReadOnlyList<IEvalScorer> _scorers;
    private readonly List<EvalRunReport> _evaluatedReports = [];

    /// <summary>
    /// Creates the scorer.
    /// </summary>
    /// <param name="sampleRate">
    /// The share of runs to score, from 0 to 1. The default is 1, which scores every run.
    /// </param>
    /// <param name="scorers">
    /// The scorers to use, or <c>null</c> for the status-and-steps scorer and the personal-data
    /// scorer.
    /// </param>
    /// <seealso cref="IEvalScorer"/>
    public OnlineQualityScorer(double sampleRate = 1.0, IEnumerable<IEvalScorer>? scorers = null)
    {
        _sampleRate = Math.Clamp(sampleRate, 0.0, 1.0);
        _scorers = scorers?.ToList() ?? [new RunStatusSpanScorer(), new PiiLeakAbsenceScorer()];
    }

    /// <summary>
    /// Gets the reports of the runs that were scored.
    /// </summary>
    /// <seealso cref="OnlineQualityScorer"/>
    /// <seealso cref="EvalRunReport"/>
    public IReadOnlyList<EvalRunReport> EvaluatedReports => _evaluatedReports;

    /// <summary>
    /// Decides whether to score a run. The same run always gets the same answer.
    /// </summary>
    /// <param name="runId">
    /// The run.
    /// </param>
    /// <returns>
    /// <c>true</c> if the run should be scored.
    /// </returns>
    /// <seealso cref="OnlineQualityScorer"/>
    public bool ShouldSample(string runId)
    {
        if (_sampleRate <= 0.0) return false;
        if (_sampleRate >= 1.0) return true;
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(runId ?? ""));
        var bucket = (BinaryPrimitivesReadUInt32(hash) % 10_000) / 10_000.0;
        return bucket < _sampleRate;
    }

    /// <summary>
    /// Scores a finished run if it is in the sample.
    /// </summary>
    /// <param name="run">
    /// The run.
    /// </param>
    /// <param name="context">
    /// Extra input for the scorers, or <c>null</c>.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The report, or <c>null</c> if the run was not in the sample.
    /// </returns>
    /// <seealso cref="OnlineQualityScorer"/>
    /// <seealso cref="EvalRunReport"/>
    /// <seealso cref="EvalScorerContext"/>
    public Task<EvalRunReport?> EnqueueCompletedRunAsync(RunRecord run, EvalScorerContext? context = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(run);
        if (!ShouldSample(run.Id))
            return Task.FromResult<EvalRunReport?>(null);

        var scores = _scorers.Select(s => s.Score(run, context)).ToList();
        var passed = scores.All(s => s.HasPassed);
        var avgScore = scores.Count == 0 ? 1.0 : scores.Average(s => s.Score);
        var attrs = new Dictionary<string, string>(run.Attributes ?? new Dictionary<string, string>(), StringComparer.Ordinal)
        {
            ["sf.ai.eval.online_passed"] = passed ? "true" : "false",
            ["sf.ai.eval.online_score"] = avgScore.ToString("0.####", CultureInfo.InvariantCulture),
        };
        var annotated = run with { Attributes = attrs };
        var report = new EvalRunReport(run.Id, annotated, passed, scores);
        _evaluatedReports.Add(report);
        return Task.FromResult<EvalRunReport?>(report);
    }

    private static uint BinaryPrimitivesReadUInt32(byte[] bytes) =>
        ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
}
