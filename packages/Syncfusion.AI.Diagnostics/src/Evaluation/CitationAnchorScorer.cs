using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Checks that every citation of an answer has the information needed to show its source.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
/// using Syncfusion.AI.Diagnostics;
///
/// var turn = new ModelTurn(Text: "Rome is the capital [doc-1].");
/// var runner = new SfRunner(new DelegateProvider { Complete = (messages, tools, ct) =&gt;
/// Task.FromResult(turn) });
/// var run = await runner.RunAsync("Capital of Italy?");
/// var context = new EvalScorerContext(
///     ValidDocumentIds: new HashSet&lt;string&gt; { "doc-1" });
///
/// var result = new CitationAnchorScorer().Score(run, context);
/// Console.WriteLine($"{result.HasPassed} {result.Score}"); // True 1
/// </code>
/// </example>
/// <seealso cref="IEvalScorer"/>
public sealed class CitationAnchorScorer : IEvalScorer
{
    private readonly bool _requireAnchor;

    /// <summary>
    /// Creates the scorer.
    /// </summary>
    /// <param name="settings">
    /// Whether a citation without an anchor fails, or <c>null</c> for the defaults.
    /// </param>
    /// <seealso cref="CitationAnchorScorer"/>
    /// <seealso cref="CitationAnchorScorerOptions"/>
    public CitationAnchorScorer(CitationAnchorScorerOptions? settings = null) => _requireAnchor = settings?.IsAnchorRequired ?? true;

    /// <inheritdoc/>
    public string ScorerId => "CitationAnchorScorer";

    /// <inheritdoc/>
    public EvalScoreResult Score(RunRecord produced, EvalScorerContext? context = null)
    {
        var citations = produced.Messages
            .Where(m => m.Role == RunMessageKind.Assistant && m.Citations is not null)
            .SelectMany(m => m.Citations!)
            .ToList();

        foreach (var cit in citations)
        {
            if (string.IsNullOrWhiteSpace(cit.Id) || cit.Index < 1 || string.IsNullOrWhiteSpace(cit.Title))
                return new EvalScoreResult(ScorerId, false, 0.0, $"Citation '{cit.Id}' is missing required metadata.");

            if (cit.Anchor is null && _requireAnchor)
                return new EvalScoreResult(ScorerId, false, 0.0, $"Citation '{cit.Id}' has no anchor.");

            if (cit.Anchor is { } anchor && CheckAnchor(cit, anchor, context) is { } failure)
                return failure;
        }
        return new EvalScoreResult(ScorerId, true, 1.0);
    }

    // The failing result for a citation's anchor, or null when the anchor is valid.
    private EvalScoreResult? CheckAnchor(CitationSource cit, CitationPageAnchor anchor, EvalScorerContext? context)
    {
        if (string.IsNullOrWhiteSpace(anchor.DocumentId) || anchor.PageNumber < 1)
            return new EvalScoreResult(ScorerId, false, 0.0, $"Citation '{cit.Id}' has invalid DocumentId or PageNumber.");
        if (context?.ValidDocumentIds is { Count: > 0 } validDocs && !validDocs.Contains(anchor.DocumentId))
            return new EvalScoreResult(ScorerId, false, 0.0, $"Citation references unauthorized or unknown document '{anchor.DocumentId}'.");
        if (anchor.BoundingBox is { } bbox && (bbox.Count != 4 || bbox.Any(v => v < 0.0 || v > 1.0)))
            return new EvalScoreResult(ScorerId, false, 0.0, $"Citation '{cit.Id}' has out-of-range boundingBox.");
        return null;
    }
}
