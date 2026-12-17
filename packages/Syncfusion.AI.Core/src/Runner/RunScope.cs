
namespace Syncfusion.AI.Core;

/// <summary>
/// Gives the id of the run whose tool call is executing. <see cref="SfRunner"/> sets it around each
/// tool handler, so a tool
/// (such as a sandbox command) can tag what it starts with the run that owns it.
/// </summary>
internal static class RunScope
{
    private static readonly AsyncLocal<string?> Current = new();

    /// <summary>
    /// Gets the id of the current run, or <c>null</c> outside a tool call.
    /// </summary>
    public static string? CurrentRunId => Current.Value;

    /// <summary>
    /// Makes <paramref name="runId"/> the current run until the returned scope is disposed.
    /// </summary>
    /// <param name="runId">
    /// The run.
    /// </param>
    /// <returns>
    /// A scope that restores the previous run when disposed.
    /// </returns>
    public static IDisposable Enter(string runId)
    {
        var previous = Current.Value;
        Current.Value = runId;
        return new Restore(previous);
    }

    private sealed class Restore(string? previous) : IDisposable
    {
        public void Dispose() => Current.Value = previous;
    }
}
