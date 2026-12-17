namespace Syncfusion.AI.Contract;

/// <summary>
/// Decides whether one call needs a person's approval. A throw fails the run with
/// <c>runner.step_hook_failed</c>.
/// </summary>
/// <param name="context">
/// The call's input, id, messages and tool context.
/// </param>
/// <returns>
/// <c>true</c> when a person must approve the call.
/// </returns>
public delegate ValueTask<bool> NeedsApprovalPredicate(NeedsApprovalContext context);
