using System.Text.Json;

namespace Syncfusion.AI.Core;

/// <summary>
/// The tool call a tool approval function is asked about.
/// </summary>
/// <param name="ToolCallId">
/// The id of the call.
/// </param>
/// <param name="ToolName">
/// The name of the tool.
/// </param>
/// <param name="Input">
/// The input the model gave.
/// </param>
/// <seealso cref="ToolApprovalContext"/>
public sealed record ToolApprovalCall(string ToolCallId, string ToolName, JsonElement Input);
