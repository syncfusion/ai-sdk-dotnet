using System.Globalization;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Ranks models for a goal: <c>cheap</c>, <c>fast</c> or <c>best</c>.
/// </summary>
/// <seealso cref="RouteTierPolicy"/>
public static class RouteAliasRanker
{
    /// <summary>
    /// Ranks models for a goal.
    /// </summary>
    /// <param name="objective">
    /// The goal: <c>cheap</c> (lowest input price first), <c>fast</c> (lowest measured latency
    /// first) or <c>best</c> (highest quality first).
    /// </param>
    /// <param name="models">
    /// The models to rank.
    /// </param>
    /// <returns>
    /// The ranked models. Models without the data needed for the goal are left out. An unknown goal
    /// returns an empty list.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="models"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="RouteAliasRanker"/>
    /// <seealso cref="RouteRankedCandidate"/>
    /// <seealso cref="RouteModelCandidate"/>
    public static IReadOnlyList<RouteRankedCandidate> Rank(
        string objective,
        IEnumerable<RouteModelCandidate> models)
    {
        ArgumentNullException.ThrowIfNull(models);
        var list = models.ToList();
        return (objective ?? "").Trim().ToLowerInvariant() switch
        {
            "cheap" => list
                .Where(m => m.InputPricePerMTok.HasValue)
                .OrderBy(m => m.InputPricePerMTok!.Value)
                .ThenBy(m => m.OutputPricePerMTok ?? decimal.MaxValue)
                .Select(m => new RouteRankedCandidate(
                    m.ModelId,
                    m.Provider,
                    m.InputPricePerMTok!.Value,
                    string.Create(CultureInfo.InvariantCulture, $"cheapest: input ${m.InputPricePerMTok!.Value:0.00}/MTok (source: {m.InputPriceSource})")))
                .ToList(),
            "fast" => list
                .Where(m => m.RouteLatencyRecord.HasValue && m.LatencySampleCount > 0)
                .OrderBy(m => m.RouteLatencyRecord!.Value)
                .Select(m => new RouteRankedCandidate(
                    m.ModelId,
                    m.Provider,
                    (decimal)m.RouteLatencyRecord!.Value,
                    string.Create(CultureInfo.InvariantCulture, $"fastest: {m.RouteLatencyRecord!.Value:0} ms EWMA over {m.LatencySampleCount} observations (measured)")))
                .ToList(),
            "best" => list
                .Where(m => m.QualityScore.HasValue)
                .OrderByDescending(m => m.QualityScore!.Value)
                .Select(m => new RouteRankedCandidate(
                    m.ModelId,
                    m.Provider,
                    (decimal)m.QualityScore!.Value,
                    string.Create(CultureInfo.InvariantCulture, $"highest quality: {m.QualityScore!.Value:0.0}/10 (source: {m.QualityScoreSource})")))
                .ToList(),
            _ => [],
        };
    }
}
