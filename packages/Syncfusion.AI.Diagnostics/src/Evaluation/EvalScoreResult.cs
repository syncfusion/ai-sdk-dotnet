using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

// ============================================================================
// Pre-built evaluation scorers, release gate packs and the CLI
// ============================================================================

/// <summary>
/// The score that a scorer gave a run.
/// </summary>
/// <param name="ScorerId">
/// The scorer.
/// </param>
/// <param name="HasPassed">
/// <c>true</c> if the run passed.
/// </param>
/// <param name="Score">
/// The score from 0 to 1.
/// </param>
/// <param name="Reason">
/// Why the run did not pass, or <c>null</c>.
/// </param>
/// <param name="DetectedTypes">
/// The kinds of private data a PII scorer found, or <c>null</c>.
/// </param>
/// <seealso cref="EvalRunReport"/>
/// <seealso cref="IEvalScorer"/>
/// <seealso cref="ToolCallEquivalenceScorer"/>
public sealed record EvalScoreResult(
    string ScorerId,
    [property: System.Text.Json.Serialization.JsonPropertyName("passed")] bool HasPassed,
    double Score,
    string? Reason = null,
    IReadOnlyList<PiiKind>? DetectedTypes = null);
