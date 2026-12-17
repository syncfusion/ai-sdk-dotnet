using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Scores a retrieval-based answer for groundedness, relevance of the sources and sufficiency of
/// the sources.
/// </summary>
internal static class RagTriadScorer
{
    /// <summary>
    /// The number of levels of each criterion: 4.
    /// </summary>
    public const int CriteriaLevelCount = 4;
    /// <summary>
    /// The confidence below which an answer counts as unresolved: 0.5.
    /// </summary>
    public const double UnresolvedConfidenceThreshold = 0.5;

    /// <summary>
    /// Converts a level of a criterion to a score from 0 to 1.
    /// </summary>
    /// <param name="levelIndex">
    /// The level.
    /// </param>
    /// <param name="totalLevels">
    /// The number of levels. The default is <see cref="CriteriaLevelCount"/>.
    /// </param>
    /// <returns>
    /// The score.
    /// </returns>
    public static double NormalizeLevel(int levelIndex, int totalLevels = CriteriaLevelCount)
    {
        if (totalLevels <= 1) return 0.0;
        var clamped = Math.Clamp(levelIndex, 0, totalLevels - 1);
        return Math.Round((double)clamped / (totalLevels - 1), 4);
    }

    /// <summary>
    /// Scores an answer.
    /// </summary>
    /// <param name="question">
    /// The question.
    /// </param>
    /// <param name="answer">
    /// The answer.
    /// </param>
    /// <param name="retrievedChunks">
    /// The sources that were retrieved, or <c>null</c>. Without sources, the answer is unresolved
    /// with all scores at 0.
    /// </param>
    /// <param name="judge">
    /// Rates the three criteria from level numbers, required when there are sources.
    /// </param>
    /// <returns>
    /// The scores.
    /// </returns>
    public static async Task<RagTriadMetrics> EvaluateAsync(
        string question,
        string answer,
        IReadOnlyList<string>? retrievedChunks,
        Func<string, string, IReadOnlyList<string>, Task<(int GroundednessLevel, int RelevanceLevel, int SufficiencyLevel)>>? judge = null)
    {
        if (retrievedChunks is null || retrievedChunks.Count == 0)
        {
            return new RagTriadMetrics(0.0, 0.0, 0.0, 0.0, true);
        }

        ArgumentNullException.ThrowIfNull(judge);

        var (gLvl, rLvl, sLvl) = await judge(question, answer, retrievedChunks).ConfigureAwait(false);

        var g = NormalizeLevel(gLvl);
        var r = NormalizeLevel(rLvl);
        var s = NormalizeLevel(sLvl);
        return new RagTriadMetrics(g, r, s, r, r < UnresolvedConfidenceThreshold);
    }
}
