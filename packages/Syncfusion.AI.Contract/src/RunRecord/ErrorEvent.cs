namespace Syncfusion.AI.Contract;

/// <summary>
/// The run failed. The last event of such a run.
/// </summary>
/// <param name="Error">
/// Why the run failed.
/// </param>
/// <seealso cref="AIException"/>
/// <seealso cref="RunEvent"/>
public sealed record ErrorEvent(AIException Error) : RunEvent;
