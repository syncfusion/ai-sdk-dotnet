namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>step.finished</c>.
/// </summary>
/// <param name="StepIndex">
/// The 0-based step number.
/// </param>
/// <param name="FinishReason">
/// Why the step's model call stopped, or <c>null</c>.
/// </param>
/// <param name="Usage">
/// The tokens of the step's model call, or <c>null</c>.
/// </param>
/// <param name="ToolCallIds">
/// The ids of the tool calls the step asked for.
/// </param>
/// <seealso cref="FinishReason"/>
/// <seealso cref="ModelTokenCounts"/>
/// <seealso cref="RunUpdatePayload"/>
public sealed record StepFinishedPayload(int StepIndex, FinishReason? FinishReason, ModelTokenCounts? Usage, IReadOnlyList<string> ToolCallIds) : RunUpdatePayload;
