using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

// ============================================================================
// SimulationRunner and OnlineQualityScorer
// ============================================================================

/// <summary>
/// A simulated user who talks to an agent to reach a goal.
/// </summary>
/// <param name="PersonaId">
/// The persona.
/// </param>
/// <param name="Goal">
/// What the user wants.
/// </param>
/// <param name="ScriptedUserTurns">
/// What the user says, in order.
/// </param>
/// <param name="MaxTurns">
/// The most turns. The default is 5.
/// </param>
internal sealed record SimulationPersonaOptions(
    string PersonaId,
    string Goal,
    IReadOnlyList<string> ScriptedUserTurns,
    int MaxTurns = 5);
