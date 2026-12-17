using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// The overall result of an evaluation.
/// </summary>
/// <param name="Verdict">
/// <c>pass</c>, <c>fail</c> or <c>needs_review</c>.
/// </param>
/// <param name="PassRate">
/// The share of criteria that passed.
/// </param>
/// <param name="PassedCount">
/// The number of criteria that passed.
/// </param>
/// <param name="FailedCount">
/// The number of criteria that failed.
/// </param>
/// <param name="OverallConfidence">
/// How sure the judge is overall.
/// </param>
/// <seealso cref="EvalCriteriaJudge"/>
public sealed record EvalRollupSummary(
    string Verdict,
    double PassRate,
    int PassedCount,
    int FailedCount,
    double OverallConfidence);
