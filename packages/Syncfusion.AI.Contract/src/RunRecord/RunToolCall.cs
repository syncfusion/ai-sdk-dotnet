namespace Syncfusion.AI.Contract;

/// <summary>
/// A tool call a step made. <c>InputJson</c> is <c>{}</c> when the record does not hold the input.
/// </summary>
/// <param name="ToolCallId">
/// The tool call id.
/// </param>
/// <param name="ToolName">
/// The tool name.
/// </param>
/// <param name="InputJson">
/// The input as JSON text. Defaults to <c>"{}"</c>.
/// </param>
/// <seealso cref="RunResult"/>
/// <seealso cref="RunStep"/>
public sealed record RunToolCall(string ToolCallId, string ToolName, string InputJson = "{}");
