namespace Syncfusion.AI.Contract;

/// <summary>
/// A tool call returned.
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
/// <param name="Output">
/// What the tool returned, as text.
/// </param>
/// <param name="IsFailed">
/// <c>true</c> for a result that is an envelope or verification failure. Defaults to <c>false</c>.
/// </param>
/// <seealso cref="RunEvent"/>
public sealed record ToolResultEvent(string ToolCallId, string ToolName, string InputJson, string Output, bool IsFailed = false) : RunEvent;
