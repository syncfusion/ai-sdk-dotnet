using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// The result of a simulated conversation.
/// </summary>
/// <param name="PersonaId">
/// The persona.
/// </param>
/// <param name="GoalMet">
/// <c>true</c> if the user reached the goal.
/// </param>
/// <param name="TurnsExecuted">
/// The number of turns that were played.
/// </param>
/// <param name="Runs">
/// The run of each turn.
/// </param>
/// <param name="Rollup">
/// The overall verdict.
/// </param>
internal sealed record SimulationResult(
    string PersonaId,
    bool GoalMet,
    int TurnsExecuted,
    IReadOnlyList<RunRecord> Runs,
    EvalRollupSummary Rollup);
