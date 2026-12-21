using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Checks that a run has the expected status and the same kinds of steps. Without an expected run,
/// it checks that the run completed without errors.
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
/// var result = new RunStatusSpanScorer().Score(run);
/// Console.WriteLine($"{result.HasPassed} {result.Score}"); // True 1
/// </code>
/// </example>
/// <seealso cref="IEvalScorer"/>
public sealed class RunStatusSpanScorer : IEvalScorer
{
    /// <inheritdoc/>
    public string ScorerId => "RunStatusSpanScorer";

    /// <inheritdoc/>
    public EvalScoreResult Score(RunRecord produced, EvalScorerContext? context = null)
    {
        var expected = context?.ExpectedRun;
        if (expected is null)
        {
            var ok = produced.Status == RunStatus.Completed && produced.Spans.Count > 0 && produced.Spans.All(s => s.State != RunSpanState.Error);
            return new EvalScoreResult(ScorerId, ok, ok ? 1.0 : 0.0, ok ? null : "Run did not complete cleanly with valid spans.");
        }

        var statusMatch = produced.Status == expected.Status;
        var prodKinds = produced.Spans.Select(s => s.Kind).ToList();
        var expKinds = expected.Spans.Select(s => s.Kind).ToList();
        var spansMatch = prodKinds.SequenceEqual(expKinds);
        var passed = statusMatch && spansMatch;
        return new EvalScoreResult(
            ScorerId,
            passed,
            passed ? 1.0 : 0.0,
            passed ? null : $"Status/span mismatch: status={produced.Status} (expected {expected.Status}), spans=[{string.Join(",", prodKinds)}] (expected [{string.Join(",", expKinds)}]).");
    }
}
