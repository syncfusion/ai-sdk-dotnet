using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Maps a prompt complexity (<c>simple</c>, <c>medium</c>, <c>complex</c>) to a ranking goal
/// (<c>cheap</c>, <c>fast</c>, <c>best</c>).
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var policy = new RouteTierPolicy();
/// Console.WriteLine(policy.GetAlias("simple")); // cheap
///
/// policy.Set(new Dictionary&lt;string, string&gt; { ["simple"] = "tiny" });
/// Console.WriteLine(policy.GetAlias("simple")); // tiny
/// </code>
/// </example>
/// <seealso cref="RouteHeuristicClassifier"/>
/// <seealso cref="RouteAliasRanker"/>
public sealed class RouteTierPolicy
{
    /// <summary>
    /// The default map: simple to <c>cheap</c>, medium to <c>fast</c>, complex to <c>best</c>.
    /// </summary>
    /// <seealso cref="RouteTierPolicy"/>
    public static readonly IReadOnlyDictionary<string, string> DefaultAliasesByTier =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["simple"] = "cheap",
            ["medium"] = "fast",
            ["complex"] = "best",
        };

    private IReadOnlyDictionary<string, string> _map = DefaultAliasesByTier;

    /// <summary>
    /// Replaces the map.
    /// </summary>
    /// <param name="map">
    /// The new map. Keys are compared without regard to case.
    /// </param>
    /// <seealso cref="RouteTierPolicy"/>
    public void Set(IReadOnlyDictionary<string, string> map) =>
        _map = new Dictionary<string, string>(map, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the ranking goal for a complexity.
    /// </summary>
    /// <param name="tier">
    /// The complexity: <c>simple</c>, <c>medium</c> or <c>complex</c>.
    /// </param>
    /// <returns>
    /// The goal from the map, then from the default map, otherwise <c>best</c>.
    /// </returns>
    /// <seealso cref="RouteTierPolicy"/>
    public string GetAlias(string tier) =>
        _map.TryGetValue(tier, out var alias) ? alias
        : DefaultAliasesByTier.TryGetValue(tier, out var fallback) ? fallback
        : "best";
}
