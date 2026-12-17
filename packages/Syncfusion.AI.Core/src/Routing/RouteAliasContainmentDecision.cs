using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The alias chosen after checking a suggestion against an allowed list.
/// </summary>
/// <param name="SelectedAlias">
/// The alias to use.
/// </param>
/// <param name="FallbackReason">
/// <c>out_of_set</c> if the suggestion was not allowed and a fallback was used; otherwise
/// <c>null</c>.
/// </param>
/// <seealso cref="RouteKeywordTaskHeuristic.ResolveAliasWithContainment"/>
public sealed record RouteAliasContainmentDecision(
    string SelectedAlias,
    string? FallbackReason);
