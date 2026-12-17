namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>tool.input.end</c>.
/// </summary>
/// <param name="Id">
/// The id of the call.
/// </param>
/// <seealso cref="RunUpdatePayload"/>
public sealed record ToolInputEndPayload(string Id) : RunUpdatePayload;
