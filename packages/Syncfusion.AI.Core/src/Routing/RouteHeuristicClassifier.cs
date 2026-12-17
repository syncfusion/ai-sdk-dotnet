using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Syncfusion.AI.Core;

/// <summary>
/// Rates how complex a prompt is, using simple rules and no model call.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var tier = RouteHeuristicClassifier.Classify("Hi");
/// Console.WriteLine($"{tier} {RouteHeuristicClassifier.Score("Hi")}"); // simple 0
/// </code>
/// </example>
/// <seealso cref="RouteTierPolicy"/>
public static class RouteHeuristicClassifier
{
    private static readonly Regex CodeMarkers = new(@"(```|\bdef |\bclass |\bfunction |implement|refactor|debug|compile)", RegexOptions.Compiled);
    private static readonly Regex MathMarkers = new(@"(prove|derive|equation|complexity|invariant|optimis|optimiz)", RegexOptions.Compiled);
    private static readonly Regex MultiPartMarkers = new(@"(and also|\bsteps\b|\bbullets\b|first .*\bthen\b|\bcompare\b|\btrade-offs?\b|summari[sz])", RegexOptions.Compiled);
    private static readonly Regex AnalysisMarkers = new(@"(design|architectur|analyse|analyze|analysis|multi-region|step-by-step|strateg)", RegexOptions.Compiled);

    /// <summary>
    /// Classifies a prompt as <c>simple</c>, <c>medium</c> or <c>complex</c>.
    /// </summary>
    /// <param name="prompt">
    /// The prompt, or <c>null</c>.
    /// </param>
    /// <returns>
    /// <c>complex</c> for a score of 4 or more, <c>medium</c> for 2 or 3, otherwise <c>simple</c>.
    /// </returns>
    /// <seealso cref="RouteHeuristicClassifier"/>
    public static string Classify(string? prompt)
    {
        var score = Score(prompt);
        return score >= 4 ? "complex" : score >= 2 ? "medium" : "simple";
    }

    /// <summary>
    /// Scores how complex a prompt is.
    /// </summary>
    /// <param name="prompt">
    /// The prompt, or <c>null</c>.
    /// </param>
    /// <returns>
    /// A number from 0 up. Long prompts, code, math, multi-part requests and design or analysis
    /// words add points.
    /// An empty prompt scores 0.
    /// </returns>
    /// <seealso cref="RouteHeuristicClassifier"/>
    public static int Score(string? prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt)) return 0;
        var score = 0;
        var p = prompt.ToLowerInvariant();
        if (p.Length > 200) score++;
        if (p.Length > 800) score++;
        if (CodeMarkers.IsMatch(p)) score++;
        if (MathMarkers.IsMatch(p)) score++;
        if (MultiPartMarkers.IsMatch(p)) score += 2;
        if (AnalysisMarkers.IsMatch(p)) score += 2;
        return score;
    }
}
