namespace Syncfusion.AI.Contract;

/// <summary>
/// The run completed or paused. The last event of such a run.
/// </summary>
/// <param name="FinishReason">
/// The finish reason of the last step.
/// </param>
/// <param name="TotalUsage">
/// The tokens of the whole run.
/// </param>
/// <param name="StoppedBy">
/// Why the loop ended.
/// </param>
/// <param name="Result">
/// The result of the run.
/// </param>
/// <seealso cref="FinishReason"/>
/// <seealso cref="RunUsage"/>
/// <seealso cref="StoppedBy"/>
public sealed record FinishEvent(FinishReason? FinishReason, RunUsage TotalUsage, StoppedBy? StoppedBy, RunResult Result) : RunEvent;
