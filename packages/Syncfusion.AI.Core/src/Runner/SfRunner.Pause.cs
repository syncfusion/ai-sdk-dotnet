using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The pause members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    /// <summary>
    /// Keeps a run paused for <see cref="PauseTtl"/>, and drops paused runs whose time is up: a run
    /// that nobody resumes
    /// would otherwise stay in memory until the process ends.
    /// </summary>
    private void KeepPaused(RunState run)
    {
        var now = _timeProvider.GetUtcNow();
        var due = Interlocked.Read(ref _nextPauseSweepTicks);
        if (now.UtcTicks >= due && Interlocked.CompareExchange(ref _nextPauseSweepTicks, (now + PauseSweepInterval).UtcTicks, due) == due)
        {
            foreach (var (id, paused) in _paused)
            {
                // A paused run keeps its span open; end it here or the telemetry map keeps it too.
                if (paused.PausedExpiresAt is { } expiresAt && expiresAt < now && _paused.TryRemove(id, out var swept))
                    _telemetry?.RunEnded(swept.ToRecord(RunStatus.Failed, RunFailureKind.Timeout));
            }
        }
        run.PausedExpiresAt = now + PauseTtl;
        _paused[run.Id] = run;
    }
}
