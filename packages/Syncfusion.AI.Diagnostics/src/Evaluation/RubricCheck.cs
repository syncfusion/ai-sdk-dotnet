using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

// ============================================================================
// Phase 4 Unit 4.4 (E1-E3): RubricEvaluator, IRubricJudge, and RagTriadScorer
// ============================================================================

/// <summary>
/// One yes-or-no check of a rubric.
/// </summary>
/// <param name="Id">
/// The check.
/// </param>
/// <param name="Instruction">
/// The question for the judge.
/// </param>
/// <param name="ExpectedResult">
/// The answer that counts as passing. The default is <c>true</c>.
/// </param>
/// <param name="Threshold">
/// The score needed to pass, or <c>null</c> to use the default.
/// </param>
internal sealed record RubricCheck(
    string Id,
    string Instruction,
    bool ExpectedResult = true,
    double? Threshold = null);
