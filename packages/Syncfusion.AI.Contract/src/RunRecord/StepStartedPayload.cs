namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>step.started</c>.
/// </summary>
/// <param name="StepIndex">
/// The 0-based step number.
/// </param>
/// <seealso cref="RunUpdatePayload"/>
public sealed record StepStartedPayload(int StepIndex) : RunUpdatePayload;
