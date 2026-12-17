namespace Syncfusion.AI.Contract;

/// <summary>
/// A step ended.
/// </summary>
/// <param name="Step">
/// The step. Its warnings are filled only on the final result.
/// </param>
/// <param name="FinishReason">
/// Why the step's model call stopped, when the provider said.
/// </param>
/// <param name="Usage">
/// The tokens of the step's model call.
/// </param>
/// <seealso cref="RunStep"/>
/// <seealso cref="FinishReason"/>
/// <seealso cref="RunUsage"/>
public sealed record FinishStepEvent(RunStep Step, FinishReason? FinishReason, RunUsage Usage) : RunEvent;
