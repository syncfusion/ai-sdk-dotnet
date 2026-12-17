using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// The default <see cref="ISimulationRunner"/>. It scores each turn.
/// </summary>
internal sealed class SimulationRunner : ISimulationRunner
{
    private readonly IReadOnlyList<IEvalScorer> _scorers;

    /// <summary>
    /// Creates the runner.
    /// </summary>
    /// <param name="scorers">
    /// The scorers to use, or <c>null</c> for the default ones.
    /// </param>
    public SimulationRunner(IEnumerable<IEvalScorer>? scorers = null)
    {
        _scorers = scorers?.ToList() ?? [new RunStatusSpanScorer(), new PiiLeakAbsenceScorer()];
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="persona"/> is <c>null</c>.
    /// </exception>
    public async Task<SimulationResult> RunPersonaSimulationAsync(
        SimulationPersonaOptions persona,
        Func<string, int, CancellationToken, Task<RunRecord>> agentTurnExecutor,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(persona);
        ArgumentNullException.ThrowIfNull(agentTurnExecutor);

        var runs = new List<RunRecord>();
        var criteria = new List<EvalCriterionResult>();
        var maxTurns = Math.Min(persona.MaxTurns, Math.Max(1, persona.ScriptedUserTurns.Count));

        for (var i = 0; i < maxTurns; i++)
        {
            var prompt = persona.ScriptedUserTurns[i];
            var run = await agentTurnExecutor(prompt, i, ct).ConfigureAwait(false);
            runs.Add(run);
            foreach (var scorer in _scorers)
            {
                var score = scorer.Score(run);
                criteria.Add(new EvalCriterionResult("simulation", $"{scorer.ScorerId}:turn-{i + 1}", score.HasPassed, IsCritical: scorer.ScorerId == "PiiLeakAbsenceScorer", Confidence: score.Score));
            }
        }

        var rollup = EvalCriteriaJudge.RollupVerdict(criteria);
        return new SimulationResult(persona.PersonaId, rollup.Verdict == "pass", runs.Count, runs, rollup);
    }
}
