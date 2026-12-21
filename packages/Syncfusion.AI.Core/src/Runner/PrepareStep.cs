using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Runs before each model call and may change what that call sends. The run fails with
/// <c>runner.step_hook_failed</c> when it throws.
/// </summary>
/// <param name="context">
/// The step number, steps, messages, model and contexts.
/// </param>
/// <returns>
/// The changes for this call, or <c>null</c> for none.
/// </returns>
public delegate ValueTask<PrepareStepResult?> PrepareStep(PrepareStepEvent context);
