using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// A model with its rank score and a short explanation.
/// </summary>
/// <param name="ModelId">
/// Model identifier.
/// </param>
/// <param name="Provider">
/// Provider name.
/// </param>
/// <param name="Score">
/// The value the ranking was based on, such as price or latency.
/// </param>
/// <param name="Reason">
/// A readable explanation of why the model ranks here.
/// </param>
/// <seealso cref="RouteAliasRanker"/>
public sealed record RouteRankedCandidate(
    string ModelId,
    string Provider,
    decimal Score,
    string Reason);
