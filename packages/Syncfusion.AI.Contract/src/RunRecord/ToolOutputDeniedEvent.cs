namespace Syncfusion.AI.Contract;

/// <summary>
/// A tool call was denied, and its handler did not run.
/// </summary>
/// <param name="ToolCallId">
/// The id of the call.
/// </param>
/// <param name="ToolName">
/// The name of the tool.
/// </param>
/// <seealso cref="RunEvent"/>
public sealed record ToolOutputDeniedEvent(string ToolCallId, string ToolName) : RunEvent;
