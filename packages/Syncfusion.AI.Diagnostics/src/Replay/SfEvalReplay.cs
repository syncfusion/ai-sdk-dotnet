using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

// ============================================================================
// SfEvalReplay and RecordOrReplay
// ============================================================================

/// <summary>
/// Replays a saved run through a runner and checks the new result, to catch changes in behavior.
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
/// // Replays the saved run's first message through the runner and scores the new run.
/// var replayed = await SfEvalReplay.ReplayAsync(
///     run,
///     (input, ct) =&gt; runner.RunAsync(input),
///     newRun =&gt; newRun.Status == RunStatus.Completed);
/// Console.WriteLine(replayed.Status); // Completed
/// </code>
/// </example>
/// <seealso cref="ReplayMode"/>
public static class SfEvalReplay
{
    /// <summary>
    /// Runs the first message of a saved run again and checks the result with a function.
    /// </summary>
    /// <param name="saved">
    /// The saved run.
    /// </param>
    /// <param name="runner">
    /// Runs a request and returns the run.
    /// </param>
    /// <param name="score">
    /// Returns <c>true</c> if the new run is acceptable.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The new run, linked to the saved run.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The function rejects the new run.
    /// </exception>
    /// <seealso cref="SfEvalReplay"/>
    public static async Task<RunRecord> ReplayAsync(
        RunRecord saved,
        Func<string, CancellationToken, Task<RunRecord>> runner,
        Func<RunRecord, bool> score,
        CancellationToken cancellationToken = default)
    {
        UsageTelemetry.Track(UsageTelemetry.EvalReplay);
        var input = saved.Messages.FirstOrDefault()?.Text ?? "";
        var produced = await runner(input, cancellationToken).ConfigureAwait(false);
        var replayed = produced with { SourceRunId = saved.Id };
        if (!score(replayed))
            throw new InvalidOperationException("eval scorer rejected the replay");
        return replayed;
    }

    /// <summary>
    /// Runs the first message of a saved run again and checks the result with scorers.
    /// </summary>
    /// <param name="saved">
    /// The saved run. It is also the expected run if the context has none.
    /// </param>
    /// <param name="runner">
    /// Runs a request and returns the run.
    /// </param>
    /// <param name="scorers">
    /// The scorers.
    /// </param>
    /// <param name="context">
    /// Extra input for the scorers, or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// A report with the score of each scorer.
    /// </returns>
    /// <example>
    /// <code>
    /// var report = await SfEvalReplay.ReplayWithScorersAsync(savedRun, runner,
    ///     EvalPacks.SecurityPack);
    /// if (!report.HasPassed) throw new Exception("Regression found");
    /// </code>
    /// </example>
    /// <seealso cref="SfEvalReplay"/>
    /// <seealso cref="EvalRunReport"/>
    /// <seealso cref="IEvalScorer"/>
    public static async Task<EvalRunReport> ReplayWithScorersAsync(
        RunRecord saved,
        Func<string, CancellationToken, Task<RunRecord>> runner,
        IEnumerable<IEvalScorer> scorers,
        EvalScorerContext? context = null,
        CancellationToken cancellationToken = default)
    {
        UsageTelemetry.Track(UsageTelemetry.EvalReplay);
        var input = saved.Messages.FirstOrDefault()?.Text ?? "";
        var produced = await runner(input, cancellationToken).ConfigureAwait(false);
        var replayed = produced with { SourceRunId = saved.Id };
        var ctx = (context ?? new EvalScorerContext()) with { ExpectedRun = context?.ExpectedRun ?? saved };
        var results = scorers.Select(s => s.Score(replayed, ctx)).ToList();
        var passed = results.All(r => r.HasPassed);
        return new EvalRunReport(saved.Id, replayed, passed, results);
    }

    /// <summary>
    /// Runs the first message of a saved run again with a run executor and checks the result with a
    /// function.
    /// </summary>
    /// <param name="saved">
    /// The saved run.
    /// </param>
    /// <param name="executor">
    /// Runs a request and returns the run.
    /// </param>
    /// <param name="score">
    /// Returns <c>true</c> if the new run is acceptable.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The new run, linked to the saved run.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The function rejects the new run.
    /// </exception>
    /// <seealso cref="SfEvalReplay"/>
    public static Task<RunRecord> ReplayAsync(RunRecord saved, IRunExecutor executor, Func<RunRecord, bool> score, CancellationToken cancellationToken = default)
        => ReplayAsync(saved, executor.RunAsync, score, cancellationToken);

    /// <summary>
    /// Runs the first message of a saved run again with a run executor and checks the result with
    /// scorers.
    /// </summary>
    /// <param name="saved">
    /// The saved run. It is also the expected run if the context has none.
    /// </param>
    /// <param name="executor">
    /// Runs a request and returns the run.
    /// </param>
    /// <param name="scorers">
    /// The scorers.
    /// </param>
    /// <param name="context">
    /// Extra input for the scorers, or <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// A report with the score of each scorer.
    /// </returns>
    /// <seealso cref="SfEvalReplay"/>
    /// <seealso cref="EvalRunReport"/>
    /// <seealso cref="IEvalScorer"/>
    public static Task<EvalRunReport> ReplayWithScorersAsync(
        RunRecord saved, IRunExecutor executor, IEnumerable<IEvalScorer> scorers, EvalScorerContext? context = null, CancellationToken cancellationToken = default)
        => ReplayWithScorersAsync(saved, executor.RunAsync, scorers, context, cancellationToken);
}
