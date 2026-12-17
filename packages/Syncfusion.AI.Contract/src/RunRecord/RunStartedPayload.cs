namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>run.started</c>.
/// </summary>
/// <param name="StartedAt">
/// When the run started, as an RFC 3339 UTC timestamp.
/// </param>
/// <param name="ThreadId">
/// The thread of the run, or <c>null</c>.
/// </param>
/// <seealso cref="RunUpdatePayload"/>
public sealed record RunStartedPayload(string StartedAt, string? ThreadId = null) : RunUpdatePayload;
