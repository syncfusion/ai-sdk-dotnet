using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Keeps recorded runs so tests can replay them without calling a model.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
/// using Syncfusion.AI.Diagnostics;
///
/// var turn = new ModelTurn(Text: "Rome.");
/// var runner = new SfRunner(new DelegateProvider { Complete = (messages, tools, ct) =&gt;
/// Task.FromResult(turn) });
/// var run = await runner.RunAsync("Capital of Italy?");
///
/// var controller = new ReplayController(ReplayMode.Replay, [run]);
///
/// // The recorded run comes back; the live runner is never called.
/// var replayed = await controller.ExecuteAsync(
///     run.Id, _ =&gt; throw new InvalidOperationException("No live call."));
/// Console.WriteLine(replayed.SourceRunId == run.Id); // True
/// </code>
/// </example>
/// <seealso cref="ReplayMode"/>
public sealed class ReplayController
{
    private readonly Dictionary<string, RunRecord> _cassettes = new(StringComparer.Ordinal);

    /// <summary>
    /// Creates the controller.
    /// </summary>
    /// <param name="mode">
    /// How recorded runs are used. The default is <see cref="ReplayMode.RecordOrReplay"/>.
    /// </param>
    /// <param name="seededRuns">
    /// Runs to start with, or <c>null</c>.
    /// </param>
    /// <seealso cref="ReplayMode"/>
    public ReplayController(ReplayMode mode = ReplayMode.RecordOrReplay, IEnumerable<RunRecord>? seededRuns = null)
    {
        Mode = mode;
        UsageTelemetry.Track(UsageTelemetry.EvalReplay);
        if (seededRuns is null) return;
        foreach (var run in seededRuns)
            _cassettes[run.Id] = run;
    }

    /// <summary>
    /// Gets how recorded runs are used.
    /// </summary>
    /// <seealso cref="ReplayController"/>
    /// <seealso cref="ReplayMode"/>
    public ReplayMode Mode { get; }

    /// <summary>
    /// Adds a recorded run.
    /// </summary>
    /// <param name="run">
    /// The run.
    /// </param>
    /// <seealso cref="ReplayController"/>
    public void Seed(RunRecord run) => _cassettes[run.Id] = run;

    /// <summary>
    /// Gets a run, from the recordings or from the live runner, depending on the mode.
    /// </summary>
    /// <param name="keyOrRunId">
    /// The key of the recording.
    /// </param>
    /// <param name="liveRunner">
    /// Runs the request live.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The run.
    /// </returns>
    /// <seealso cref="ReplayController"/>
    public async Task<RunRecord> ExecuteAsync(
        string keyOrRunId,
        Func<CancellationToken, Task<RunRecord>> liveRunner,
        CancellationToken ct = default)
    {
        if (Mode is ReplayMode.Replay or ReplayMode.RecordOrReplay)
        {
            if (_cassettes.TryGetValue(keyOrRunId, out var recorded))
                return recorded with { SourceRunId = recorded.Id };
            if (Mode == ReplayMode.Replay)
                throw new KeyNotFoundException($"No recorded cassette found for '{keyOrRunId}' in Replay mode.");
        }

        var live = await liveRunner(ct).ConfigureAwait(false);
        _cassettes[keyOrRunId] = live;
        return live;
    }
}
