namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>run.completed</c>, <c>run.failed</c>, <c>run.cancelled</c> and
/// <c>run.paused</c>.
/// </summary>
/// <param name="Record">
/// The run record.
/// </param>
/// <seealso cref="RunRecord"/>
/// <seealso cref="RunUpdatePayload"/>
public sealed record RunRecordPayload(RunRecord Record) : RunUpdatePayload;
