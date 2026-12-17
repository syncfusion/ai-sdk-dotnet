using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Turns a rubric into questions for a judge and combines the answers into a verdict.
/// </summary>
internal static class RubricEvaluator
{
    /// <summary>
    /// The question that asks the judge whether the state contains the information that the
    /// expected response needs.
    /// </summary>
    public const string OutputsQuestion =
        "Is the state contextually similar to the expected_response? Return true only when the state contains sufficient information relevant to the expected_response. Semantically equivalent wording and valid paraphrasing are acceptable.";

    /// <summary>
    /// Turns a rubric into questions and a plan.
    /// </summary>
    /// <param name="rubric">
    /// The rubric.
    /// </param>
    /// <param name="defaultThreshold">
    /// The score needed to pass when a check has none, from 0 to 1. The default is 0.8.
    /// </param>
    /// <returns>
    /// The questions and the plan.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="defaultThreshold"/> is outside the range 0 to 1.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The rubric has no group.
    /// </exception>
    public static (IReadOnlyDictionary<string, object> Questions, RubricPlan Plan) Flatten(
        RubricDefinition rubric,
        double defaultThreshold = 0.8)
    {
        ArgumentNullException.ThrowIfNull(rubric);
        if (defaultThreshold is < 0.0 or > 1.0)
            throw new ArgumentOutOfRangeException(nameof(defaultThreshold), "RubricEvaluator.Flatten requires defaultThreshold in [0, 1].");
        if (rubric.Groups is null || rubric.Groups.Count == 0)
            throw new ArgumentException("Invalid evaluation_criteria: at least one group is required.", nameof(rubric));

        var questions = new Dictionary<string, object>(StringComparer.Ordinal);
        var planGroups = new List<RubricPlanGroup>();

        foreach (var group in rubric.Groups)
        {
            var checkIds = new List<string>();
            var processedChecks = new List<(string Id, string Instruction, bool ExpectedResult, double Threshold)>();

            if (group.Checks is { Count: > 0 })
            {
                foreach (var check in group.Checks)
                {
                    questions[check.Id] = new { type = "noul", instructions = check.Instruction };
                    checkIds.Add(check.Id);
                    processedChecks.Add((check.Id, check.Instruction, check.ExpectedResult, check.Threshold ?? defaultThreshold));
                }
            }
            else if (group.Outputs is { Count: > 0 })
            {
                foreach (var output in group.Outputs)
                {
                    questions[output.Id] = new
                    {
                        type = "noul",
                        instructions = new
                        {
                            expected_response = output.Instruction,
                            question = OutputsQuestion,
                        },
                    };
                    checkIds.Add(output.Id);
                    processedChecks.Add((output.Id, output.Instruction, true, defaultThreshold));
                }
            }

            var mode = string.Equals(group.SuccessCriteria, "any", StringComparison.OrdinalIgnoreCase) ? "OR" : "AND";
            planGroups.Add(new RubricPlanGroup(group.Id, mode, checkIds, processedChecks));
        }

        return (questions, new RubricPlan(planGroups));
    }

    /// <summary>
    /// Combines the judge's answers into a verdict.
    /// </summary>
    /// <param name="answers">
    /// The judge's score for each question.
    /// </param>
    /// <param name="plan">
    /// The plan.
    /// </param>
    /// <returns>
    /// The verdict.
    /// </returns>
    public static RubricResult Rollup(
        IReadOnlyDictionary<string, double> answers,
        RubricPlan plan)
    {
        ArgumentNullException.ThrowIfNull(answers);
        ArgumentNullException.ThrowIfNull(plan);

        var perCheck = new Dictionary<string, RubricCheckResult>(StringComparer.Ordinal);
        var perGroup = new Dictionary<string, bool>(StringComparer.Ordinal);

        foreach (var group in plan.Groups)
        {
            var groupResults = new List<bool>();
            for (var i = 0; i < group.CheckIds.Count; i++)
            {
                var id = group.CheckIds[i];
                var check = group.Checks[i];
                if (!answers.TryGetValue(id, out var noul) || double.IsNaN(noul) || noul < 0.0 || noul > 1.0)
                {
                    perCheck[id] = new RubricCheckResult(0.0, false, $"Missing or malformed Noul answer for \"{id}\" in group \"{group.Id}\".");
                    groupResults.Add(false);
                    continue;
                }

                var thresholdResult = noul >= check.Threshold;
                var pass = thresholdResult == check.ExpectedResult;
                perCheck[id] = new RubricCheckResult(noul, pass);
                groupResults.Add(pass);
            }

            var groupPass = string.Equals(group.Mode, "AND", StringComparison.OrdinalIgnoreCase)
                ? groupResults.All(x => x)
                : groupResults.Any(x => x);
            perGroup[group.Id] = groupPass;
        }

        var allPass = plan.Groups.All(g => perGroup.GetValueOrDefault(g.Id));
        return new RubricResult(allPass ? "Passed" : "Failed", perCheck, perGroup);
    }
}
