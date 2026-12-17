namespace Syncfusion.AI.Contract;

/// <summary>
/// The run was cancelled. The last event of such a run.
/// </summary>
/// <param name="Reason">
/// Why the run was cancelled, when known. Defaults to <c>null</c>.
/// </param>
/// <seealso cref="RunEvent"/>
public sealed record AbortEvent(string? Reason = null) : RunEvent;
