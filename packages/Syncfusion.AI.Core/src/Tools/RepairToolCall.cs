using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Called once for a call to an unknown or inactive tool, or with input that fails validation. A
/// returned call is checked again and used when valid;
/// <c>null</c>, a second failure or a throw keeps the failed result (a throw also warns
/// <c>tool_repair_failed</c>).
/// </summary>
/// <param name="context">
/// The failed call and why.
/// </param>
/// <returns>
/// The repaired call, or <c>null</c>.
/// </returns>
public delegate ValueTask<CallbackToolCall?> RepairToolCall(RepairToolCallContext context);
