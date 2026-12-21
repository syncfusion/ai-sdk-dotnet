using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// A model that can be ranked by cost, speed or quality.
/// </summary>
/// <param name="ModelId">
/// Model identifier.
/// </param>
/// <param name="Provider">
/// Provider name.
/// </param>
/// <param name="InputPricePerMTok">
/// Price in US dollars per million input tokens, or <c>null</c>.
/// </param>
/// <param name="InputPriceSource">
/// Where the price came from, such as <c>catalog</c>.
/// </param>
/// <param name="OutputPricePerMTok">
/// Price in US dollars per million output tokens, or <c>null</c>.
/// </param>
/// <param name="RouteLatencyRecord">
/// Moving average of measured latency in milliseconds, or <c>null</c>.
/// </param>
/// <param name="LatencySampleCount">
/// Number of latency measurements behind the average.
/// </param>
/// <param name="QualityScore">
/// Quality rating from 0 to 10, or <c>null</c>.
/// </param>
/// <param name="QualityScoreSource">
/// Where the rating came from, such as <c>catalog</c>.
/// </param>
/// <seealso cref="RouteAliasRanker"/>
public sealed record RouteModelCandidate(
    string ModelId,
    string Provider,
    decimal? InputPricePerMTok = null,
    string InputPriceSource = "catalog",
    decimal? OutputPricePerMTok = null,
    double? RouteLatencyRecord = null,
    int LatencySampleCount = 0,
    double? QualityScore = null,
    string QualityScoreSource = "catalog");
