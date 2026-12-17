using System.Text.Json;

namespace Syncfusion.AI.Core;

/// <summary>
/// One tool call, as the tool callbacks see it.
/// </summary>
/// <param name="ToolCallId">
/// The id of the call.
/// </param>
/// <param name="ToolName">
/// The name of the tool.
/// </param>
/// <param name="Input">
/// The input of the call.
/// </param>
/// <seealso cref="ToolExecutionStartEvent"/>
/// <seealso cref="ToolExecutionEndEvent"/>
/// <seealso cref="RepairToolCallContext"/>
public sealed record CallbackToolCall(string ToolCallId, string ToolName, JsonElement Input);
