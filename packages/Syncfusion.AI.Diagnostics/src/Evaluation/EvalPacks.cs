using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Ready-made sets of scorers.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Diagnostics;
///
/// var scorers = EvalPacks.GetPack("security");
/// Console.WriteLine(scorers.Count &gt; 0); // True
/// </code>
/// </example>
/// <seealso cref="EvalCriterionResult"/>
public static class EvalPacks
{
    /// <summary>
    /// Gets the security scorers: personal data and UI components.
    /// </summary>
    /// <seealso cref="EvalPacks"/>
    /// <seealso cref="IEvalScorer"/>
    public static IReadOnlyList<IEvalScorer> SecurityPack { get; } =
        [new PiiLeakAbsenceScorer(), new A2UiPaletteComplianceScorer()];

    /// <summary>
    /// Gets the groundedness scorers: grounding and citations.
    /// </summary>
    /// <seealso cref="EvalPacks"/>
    /// <seealso cref="IEvalScorer"/>
    public static IReadOnlyList<IEvalScorer> GroundednessPack { get; } =
        [new GroundednessScorer(), new CitationAnchorScorer()];

    /// <summary>
    /// Gets the scorers for control changes: tool calls, and status and steps.
    /// </summary>
    /// <seealso cref="EvalPacks"/>
    /// <seealso cref="IEvalScorer"/>
    public static IReadOnlyList<IEvalScorer> ControlMutationPack { get; } =
        [new ToolCallEquivalenceScorer(), new RunStatusSpanScorer()];

    /// <summary>
    /// Gets all scorers of the security, groundedness and control-change sets.
    /// </summary>
    /// <seealso cref="EvalPacks"/>
    /// <seealso cref="IEvalScorer"/>
    public static IReadOnlyList<IEvalScorer> AllGate5Scorers { get; } =
        [.. SecurityPack, .. GroundednessPack, .. ControlMutationPack];

    /// <summary>
    /// Gets the names of the packs, as <c>--pack</c> accepts them.
    /// </summary>
    /// <seealso cref="EvalPacks"/>
    public static IReadOnlyList<string> PackNames { get; } = ["security", "groundedness", "control-mutation", "all"];

    /// <summary>
    /// Gets a set of scorers by name.
    /// </summary>
    /// <param name="packName">
    /// The name: <c>security</c>, <c>groundedness</c>, <c>control-mutation</c> or <c>all</c>.
    /// </param>
    /// <returns>
    /// The scorers.
    /// </returns>
    /// <seealso cref="EvalPacks"/>
    /// <seealso cref="IEvalScorer"/>
    public static IReadOnlyList<IEvalScorer> GetPack(string packName) =>
        packName.ToLowerInvariant() switch
        {
            "security" => SecurityPack,
            "groundedness" => GroundednessPack,
            "control-mutation" or "controlmutation" => ControlMutationPack,
            "all" or "gate5" => AllGate5Scorers,
            _ => throw new ArgumentException($"Unknown eval pack '{packName}'."),
        };
}
