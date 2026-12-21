namespace Syncfusion.AI.Contract;

/// <summary>
/// Writes a tool's description for one model call. A throw fails the run with
/// <c>runner.step_hook_failed</c>.
/// </summary>
/// <param name="context">
/// The step number and runtime context.
/// </param>
/// <returns>
/// The description to send.
/// </returns>
public delegate ValueTask<string> DescriptionFactory(DescriptionContext context);
