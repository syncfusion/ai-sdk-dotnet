namespace Syncfusion.AI.Contract;

/// <summary>
/// The model asked for a tool call.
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
/// <seealso cref="RunEvent"/>
public sealed record ToolCallEvent(string ToolCallId, string ToolName, string InputJson) : RunEvent;
