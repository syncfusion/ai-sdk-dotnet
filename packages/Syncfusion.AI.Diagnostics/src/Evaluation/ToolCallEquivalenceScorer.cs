using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Checks that a run called the same tools with the same results as the expected run.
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
/// var context = new EvalScorerContext(ExpectedRun: run);
///
/// var result = new ToolCallEquivalenceScorer().Score(run, context);
/// Console.WriteLine($"{result.HasPassed} {result.Score}"); // True 1
/// </code>
/// </example>
/// <seealso cref="IEvalScorer"/>
public sealed class ToolCallEquivalenceScorer : IEvalScorer
{
    /// <inheritdoc/>
    public string ScorerId => "ToolCallEquivalenceScorer";

    /// <inheritdoc/>
    public EvalScoreResult Score(RunRecord produced, EvalScorerContext? context = null)
    {
        var expected = context?.ExpectedRun;
        if (expected is null)
            return new EvalScoreResult(ScorerId, true, 1.0, "No expected run supplied; tool calls accepted.");

        var prodTools = produced.Messages.Where(m => m.Role == RunMessageKind.Tool).Select(m => $"{m.ToolName}:{CanonicalizeJsonOrText(m.Text)}").ToList();
        var expTools = expected.Messages.Where(m => m.Role == RunMessageKind.Tool).Select(m => $"{m.ToolName}:{CanonicalizeJsonOrText(m.Text)}").ToList();
        var match = prodTools.SequenceEqual(expTools, StringComparer.Ordinal);
        return new EvalScoreResult(
            ScorerId,
            match,
            match ? 1.0 : 0.0,
            match ? null : $"Expected tool calls [{string.Join(", ", expTools)}] but got [{string.Join(", ", prodTools)}].");
    }

    private static string CanonicalizeJsonOrText(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        try
        {
            using var doc = JsonDocument.Parse(raw);
            return JsonCanonicalizer.Canonicalize(doc.RootElement);
        }
        catch
        {
            return raw;
        }
    }
}
