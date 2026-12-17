using System.Text.Json;

namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>tool.call</c>.
/// </summary>
/// <param name="ToolCallId">
/// The id of the call.
/// </param>
/// <param name="ToolName">
/// The name of the tool.
/// </param>
/// <param name="Input">
/// The input the model supplied.
/// </param>
/// <seealso cref="RunUpdatePayload"/>
public sealed record ToolCallPayload(string ToolCallId, string ToolName, JsonElement Input) : RunUpdatePayload;
