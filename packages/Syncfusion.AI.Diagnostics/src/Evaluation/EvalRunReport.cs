using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// The result of replaying a run and scoring it.
/// </summary>
/// <param name="SourceRunId">
/// The saved run that was replayed.
/// </param>
/// <param name="Run">
/// The new run.
/// </param>
/// <param name="HasPassed">
/// <c>true</c> if every scorer passed.
/// </param>
/// <param name="Scores">
/// The score of each scorer.
/// </param>
/// <seealso cref="EvalScoreResult"/>
/// <seealso cref="SfEvalReplay"/>
/// <seealso cref="OnlineQualityScorer"/>
public sealed record EvalRunReport(
    string SourceRunId,
    RunRecord Run,
    [property: System.Text.Json.Serialization.JsonPropertyName("passed")] bool HasPassed,
    IReadOnlyList<EvalScoreResult> Scores);
