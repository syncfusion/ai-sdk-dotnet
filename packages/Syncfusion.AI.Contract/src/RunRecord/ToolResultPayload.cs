using System.Text.Json;

namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>tool.result</c>.
/// </summary>
/// <param name="ToolCallId">
/// The id of the call.
/// </param>
/// <param name="ToolName">
/// The name of the tool.
/// </param>
/// <param name="Text">
/// The text the model sees, or <c>null</c>.
/// </param>
/// <param name="IsFailed">
/// <c>true</c> when the result is a failed tool message.
/// </param>
/// <param name="Value">
/// The raw JSON result when the handler returned a non-string value, or <c>null</c>.
/// </param>
/// <param name="Error">
/// The error when the call ended as a tool error, or <c>null</c>.
/// </param>
/// <param name="IsDenied">
/// <c>true</c> when the call was denied and its handler did not run.
/// </param>
/// <seealso cref="ToolResultError"/>
/// <seealso cref="RunUpdatePayload"/>
public sealed record ToolResultPayload(string ToolCallId, string ToolName, string? Text, bool IsFailed, JsonElement? Value, ToolResultError? Error, bool IsDenied) : RunUpdatePayload;
