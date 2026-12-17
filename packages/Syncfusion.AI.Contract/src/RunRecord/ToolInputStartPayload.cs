namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>tool.input.start</c>.
/// </summary>
/// <param name="Id">
/// The id of the call.
/// </param>
/// <param name="ToolName">
/// The name of the tool.
/// </param>
/// <seealso cref="RunUpdatePayload"/>
public sealed record ToolInputStartPayload(string Id, string ToolName) : RunUpdatePayload;
