namespace Syncfusion.AI.Contract;

/// <summary>
/// A step (one model call and the tool calls it asked for) started.
/// </summary>
/// <param name="StepNumber">
/// 0-based, continuing across a pause and resume.
/// </param>
/// <seealso cref="RunEvent"/>
public sealed record StartStepEvent(int StepNumber) : RunEvent;
