namespace Syncfusion.AI.Contract;

/// <summary>
/// What a tool call returned.
/// </summary>
/// <param name="ToolCallId">
/// The tool call id.
/// </param>
/// <param name="ToolName">
/// The tool name.
/// </param>
/// <param name="Output">
/// The result text.
/// </param>
/// <param name="IsFailed">
/// The tool failed. Defaults to <c>false</c>.
/// </param>
/// <param name="ValueJson">
/// The raw JSON result when the handler returned a value that is not a string. Not stored:
/// <c>null</c> on a result built from a record alone. Defaults to <c>null</c>.
/// </param>
/// <seealso cref="RunResult"/>
/// <seealso cref="RunStep"/>
public sealed record RunToolResult(string ToolCallId, string ToolName, string Output, bool IsFailed = false, string? ValueJson = null);
