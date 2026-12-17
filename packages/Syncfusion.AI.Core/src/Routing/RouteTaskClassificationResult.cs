using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The result of classifying a request's task.
/// </summary>
/// <param name="TaskType">
/// The task type.
/// </param>
/// <param name="Confidence">
/// How sure the classifier is, from 0 to 1.
/// </param>
/// <param name="Source">
/// How the type was found, such as <c>keywords</c>.
/// </param>
/// <seealso cref="RouteTaskClassificationKind"/>
/// <seealso cref="RouteKeywordTaskHeuristic"/>
public sealed record RouteTaskClassificationResult(
    RouteTaskClassificationKind TaskType,
    double Confidence,
    string Source);
