using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Extra input for scorers.
/// </summary>
/// <param name="ExpectedRun">
/// The run to compare with, or <c>null</c>.
/// </param>
/// <param name="AllowedA2UiComponents">
/// The UI components that are allowed, or <c>null</c> for the default list.
/// </param>
/// <param name="ValidDocumentIds">
/// The documents that may be cited, or <c>null</c>.
/// </param>
/// <param name="ExcludedSecretsOrPiiLiterals">
/// Texts that must not appear in the run, or <c>null</c>.
/// </param>
/// <param name="RetrievedChunks">
/// How many chunks the run retrieved. When it is above 0, the groundedness scorer wants citations
/// for factual answers.
/// </param>
/// <seealso cref="SfEvalReplay"/>
/// <seealso cref="IEvalScorer"/>
/// <seealso cref="ToolCallEquivalenceScorer"/>
public sealed record EvalScorerContext(
    RunRecord? ExpectedRun = null,
    IReadOnlySet<string>? AllowedA2UiComponents = null,
    IReadOnlySet<string>? ValidDocumentIds = null,
    IReadOnlyList<string>? ExcludedSecretsOrPiiLiterals = null,
    int RetrievedChunks = 0);
