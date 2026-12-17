namespace Syncfusion.AI.Contract;

/// <summary>
/// The model started streaming the arguments of a tool call.
/// </summary>
/// <param name="Id">
/// The id of the tool call.
/// </param>
/// <param name="ToolName">
/// The name of the tool.
/// </param>
/// <seealso cref="RunEvent"/>
public sealed record ToolInputStartEvent(string Id, string ToolName) : RunEvent;
