
namespace Syncfusion.AI.Core;

/// <summary>
/// Time limits of a run, in milliseconds. A field left <c>null</c> sets no limit.
/// </summary>
/// <param name="TotalMs">
/// The longest the run may take, checked before each model call and backoff wait. A longer run
/// fails with <c>runner.timeout</c>.
/// </param>
/// <param name="ChunkMs">
/// The longest gap between two pieces of a streaming model call, after the first piece. A longer
/// gap fails the run with <c>provider.stream_timeout</c>, without a retry.
/// </param>
/// <param name="ToolMs">
/// The longest any tool call may take. A longer call ends as a tool error <c>tool.timeout</c>.
/// </param>
/// <param name="Tools">
/// The longest a call of one tool may take, keyed <c>"&lt;toolName&gt;Ms"</c>. It wins over
/// <paramref name="ToolMs"/>.
/// </param>
/// <seealso cref="RunOptions"/>
/// <seealso cref="SfRunner"/>
public sealed record RunTimeouts(
    int? TotalMs = null,
    int? ChunkMs = null,
    int? ToolMs = null,
    IReadOnlyDictionary<string, int>? Tools = null)
{
    /// <summary>
    /// A number of milliseconds is <see cref="TotalMs"/>.
    /// </summary>
    /// <param name="totalMs">
    /// The longest the run may take.
    /// </param>
    public static implicit operator RunTimeouts(int totalMs) => new(TotalMs: totalMs);

    /// <summary>
    /// Checks every limit is at least 1.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// When a limit is below 1.
    /// </exception>
    internal RunTimeouts Validated()
    {
        Check(TotalMs, nameof(TotalMs));
        Check(ChunkMs, nameof(ChunkMs));
        Check(ToolMs, nameof(ToolMs));
        if (Tools is not null)
            foreach (var (name, ms) in Tools)
                Check(ms, $"Tools[\"{name}\"]");
        return this;
    }

    /// <summary>
    /// The limits with <paramref name="over"/> replacing them field by field.
    /// </summary>
    internal static RunTimeouts? Merge(RunTimeouts? baseline, RunTimeouts? over)
    {
        if (over is null) return baseline;
        if (baseline is null) return over;
        return new RunTimeouts(over.TotalMs ?? baseline.TotalMs, over.ChunkMs ?? baseline.ChunkMs, over.ToolMs ?? baseline.ToolMs, over.Tools ?? baseline.Tools);
    }

    /// <summary>
    /// The limit for one tool: its own <c>"&lt;name&gt;Ms"</c> entry, else <see cref="ToolMs"/>.
    /// </summary>
    internal int? ForTool(string toolName) => Tools is not null && Tools.TryGetValue(toolName + "Ms", out var ms) ? ms : ToolMs;

    private static void Check(int? ms, string field)
    {
        if (ms is < 1)
            throw new ArgumentOutOfRangeException("timeout", ms, $"timeout.{field} must be at least 1.");
    }
}
