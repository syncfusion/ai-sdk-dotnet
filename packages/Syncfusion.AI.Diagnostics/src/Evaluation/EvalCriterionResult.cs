using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// The result of one criterion of an evaluation.
/// </summary>
/// <param name="Category">
/// The category.
/// </param>
/// <param name="CriterionId">
/// The criterion.
/// </param>
/// <param name="HasPassed">
/// <c>true</c> if the criterion passed.
/// </param>
/// <param name="IsCritical">
/// <c>true</c> if a failure of this criterion fails the whole evaluation.
/// </param>
/// <param name="Confidence">
/// How sure the judge is, from 0 to 1. The default is 1.
/// </param>
/// <seealso cref="EvalCriteriaJudge"/>
public sealed record EvalCriterionResult(
    string Category,
    string CriterionId,
    [property: System.Text.Json.Serialization.JsonPropertyName("passed")] bool HasPassed,
    bool IsCritical = false,
    double Confidence = 1.0);
