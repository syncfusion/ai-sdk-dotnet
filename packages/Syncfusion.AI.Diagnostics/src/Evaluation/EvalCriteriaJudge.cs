using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Flattens rubric criteria and rolls them up into a verdict (pass at 0.80 or more with 0 failed,
/// fail
/// below 0.50 or critical failed, needs_review otherwise).
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Diagnostics;
///
/// var results = new[]
/// {
///     new EvalCriterionResult("quality", "a", true),
///     new EvalCriterionResult("quality", "b", true),
///     new EvalCriterionResult("quality", "c", true),
///     new EvalCriterionResult("quality", "d", true),
///     new EvalCriterionResult("quality", "e", false),
/// };
///
/// var summary = EvalCriteriaJudge.RollupVerdict(results);
/// Console.WriteLine($"{summary.Verdict} {summary.PassRate}"); // needs_review 0.8
/// </code>
/// </example>
/// <seealso cref="OnlineQualityScorer"/>
public static class EvalCriteriaJudge
{
    /// <summary>
    /// Turns groups of criteria into one list.
    /// </summary>
    /// <param name="categories">
    /// The criteria of each category, with a flag for critical ones.
    /// </param>
    /// <returns>
    /// The criteria with their category.
    /// </returns>
    /// <seealso cref="EvalCriteriaJudge"/>
    public static IReadOnlyList<(string Category, string CriterionId, bool IsCritical)> FlattenCriteria(
        IReadOnlyDictionary<string, IReadOnlyList<(string CriterionId, bool IsCritical)>> categories)
    {
        var list = new List<(string Category, string CriterionId, bool IsCritical)>();
        foreach (var kv in categories)
        {
            foreach (var item in kv.Value)
                list.Add((kv.Key, item.CriterionId, item.IsCritical));
        }
        return list;
    }

    /// <summary>
    /// Combines the results of all criteria into a verdict.
    /// </summary>
    /// <param name="results">
    /// The results.
    /// </param>
    /// <param name="overallConfidence">
    /// How sure the judge is overall. The default is 1.
    /// </param>
    /// <returns>
    /// The summary. The verdict is <c>fail</c> if a critical criterion failed or fewer than half
    /// passed, <c>pass</c> if none failed and at least 80 percent passed, otherwise
    /// <c>needs_review</c>. No results is <c>pass</c>.
    /// </returns>
    /// <seealso cref="EvalCriteriaJudge"/>
    /// <seealso cref="EvalRollupSummary"/>
    /// <seealso cref="EvalCriterionResult"/>
    public static EvalRollupSummary RollupVerdict(IReadOnlyList<EvalCriterionResult> results, double overallConfidence = 1.0)
    {
        if (results is null || results.Count == 0)
            return new EvalRollupSummary("pass", 1.0, 0, 0, overallConfidence);

        var passed = results.Count(r => r.HasPassed);
        var failed = results.Count - passed;
        var passRate = (double)passed / results.Count;
        var anyCriticalFailed = results.Any(r => !r.HasPassed && r.IsCritical);

        string verdict;
        if (anyCriticalFailed || passRate < 0.50)
            verdict = "fail";
        else if (failed == 0 && passRate >= 0.80)
            verdict = "pass";
        else
            verdict = "needs_review";

        return new EvalRollupSummary(verdict, Math.Round(passRate, 4), passed, failed, overallConfidence);
    }
}
