using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Plays simulated users against an agent.
/// </summary>
internal interface ISimulationRunner
{
    /// <summary>
    /// Plays a simulated conversation.
    /// </summary>
    /// <param name="persona">
    /// The simulated user.
    /// </param>
    /// <param name="agentTurnExecutor">
    /// Sends a user message, with the turn number, to the agent and returns the run.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The result.
    /// </returns>
    Task<SimulationResult> RunPersonaSimulationAsync(
        SimulationPersonaOptions persona,
        Func<string, int, CancellationToken, Task<RunRecord>> agentTurnExecutor,
        CancellationToken ct = default);
}
