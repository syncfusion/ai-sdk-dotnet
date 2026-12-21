using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Decides the approval status of one tool from the call's input.
/// </summary>
/// <param name="context">
/// The call and what surrounds it.
/// </param>
/// <returns>
/// The status.
/// </returns>
public delegate ValueTask<ToolApprovalStatus?> ToolApprovalEntryFunction(ToolApprovalEntryContext context);
