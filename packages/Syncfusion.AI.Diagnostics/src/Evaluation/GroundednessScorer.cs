using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Checks that the citation markers in an answer, such as <c>[1]</c>, point to real sources.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
/// using Syncfusion.AI.Diagnostics;
///
/// var turn = new ModelTurn(Text: "Rome is the capital of Italy.");
/// var runner = new SfRunner(new DelegateProvider { Complete = (messages, tools, ct) =&gt;
/// Task.FromResult(turn) });
/// var run = await runner.RunAsync("Capital of Italy?");
/// var context = new EvalScorerContext(RetrievedChunks: 1);
///
/// var result = new GroundednessScorer().Score(run, context);
/// Console.WriteLine($"{result.HasPassed} {result.Score} {result.Reason}"); // False 0 no_citations
/// </code>
/// </example>
/// <seealso cref="IEvalScorer"/>
public sealed class GroundednessScorer : IEvalScorer
{
    /// <inheritdoc/>
    public string ScorerId => "GroundednessScorer";

    /// <inheritdoc/>
    public EvalScoreResult Score(RunRecord produced, EvalScorerContext? context = null)
    {
        var assistantMsgs = produced.Messages.Where(m => m.Role == RunMessageKind.Assistant && !string.IsNullOrWhiteSpace(m.Text)).ToList();
        if (assistantMsgs.Count == 0)
            return new EvalScoreResult(ScorerId, false, 0.0, "No assistant response text to evaluate for groundedness.");

        var retrieved = (context?.RetrievedChunks ?? 0) > 0
            || produced.Messages.Any(m => m.Role == RunMessageKind.Tool && (m.Citations?.Count ?? 0) > 0);
        foreach (var msg in assistantMsgs)
        {
            if (CheckMessage(msg, retrieved) is { } failure)
                return failure;
        }
        return new EvalScoreResult(ScorerId, true, 1.0);
    }

    // The failing result for one assistant message, or null when its citations hold up.
    private EvalScoreResult? CheckMessage(RunMessage msg, bool retrieved)
    {
        var badgeMatches = Regex.Matches(msg.Text ?? "", @"\[(\d+)\]");
        if (badgeMatches.Count == 0 && retrieved && StatesFacts(msg.Text ?? ""))
            return new EvalScoreResult(ScorerId, false, 0.0, "no_citations");
        if (badgeMatches.Count > 0)
        {
            var indices = (msg.Citations ?? []).Select(c => c.Index).ToHashSet();
            foreach (Match m in badgeMatches)
            {
                if (int.TryParse(m.Groups[1].Value, out var idx) && !indices.Contains(idx))
                    return new EvalScoreResult(ScorerId, false, 0.0, $"Unresolved citation marker [{idx}] in assistant response.");
            }
        }
        return null;
    }

    // A sentence states a fact when, after its first word, it holds a number or a capitalised name.
    // Conversation does not.
    private static bool StatesFacts(string text) =>
        Regex.Split(text, @"(?<=[.!?])\s+").Any(sentence =>
        {
            var rest = Regex.Replace(sentence.Trim(), @"^\S+\s*", "");
            return Regex.IsMatch(rest, @"\d") || Regex.IsMatch(rest, @"\b[A-Z][a-z]+");
        });
}
