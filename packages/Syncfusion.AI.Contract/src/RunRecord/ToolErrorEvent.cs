namespace Syncfusion.AI.Contract;

/// <summary>
/// A tool call ended with an error (a throw, a timeout, an unknown tool or invalid input).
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
/// <param name="Error">
/// The error of the call.
/// </param>
/// <seealso cref="AIException"/>
/// <seealso cref="RunEvent"/>
public sealed record ToolErrorEvent(string ToolCallId, string ToolName, string InputJson, AIException Error) : RunEvent;
