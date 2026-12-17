using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Decides the approval status of every tool call of the run. A <c>null</c> answer means
/// <see cref="ToolApprovalKind.NotApplicable"/>.
/// </summary>
/// <param name="context">
/// The call and what surrounds it.
/// </param>
/// <returns>
/// The status.
/// </returns>
public delegate ValueTask<ToolApprovalStatus?> ToolApprovalFunction(ToolApprovalContext context);
