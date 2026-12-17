namespace Syncfusion.AI.Contract;

/// <summary>
/// A tool call waits for a person.
/// </summary>
/// <param name="ToolCallId">
/// The id of the call.
/// </param>
/// <param name="ToolName">
/// The name of the tool.
/// </param>
/// <param name="InputJson">
/// The input of the call, as JSON text.
/// </param>
/// <param name="Reason">
/// Why the call waits, when the policy gave a reason. Defaults to <c>null</c>.
/// </param>
/// <seealso cref="RunEvent"/>
public sealed record ToolApprovalRequestEvent(string ToolCallId, string ToolName, string InputJson, string? Reason = null) : RunEvent;
