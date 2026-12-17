namespace Syncfusion.AI.Core;

/// <summary>
/// A condition that ends the run when it returns <c>true</c>. It runs after a step whose tool calls
/// all have results.
/// </summary>
/// <param name="context">
/// The steps and usage so far.
/// </param>
/// <returns>
/// <c>true</c> to end the run.
/// </returns>
public delegate ValueTask<bool> StopCondition(StopConditionContext context);
