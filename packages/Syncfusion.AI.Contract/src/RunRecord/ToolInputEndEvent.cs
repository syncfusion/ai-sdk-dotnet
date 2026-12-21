namespace Syncfusion.AI.Contract;

/// <summary>
/// The arguments of a tool call are complete.
/// </summary>
/// <param name="Id">
/// The id of the tool call.
/// </param>
/// <seealso cref="RunEvent"/>
public sealed record ToolInputEndEvent(string Id) : RunEvent;
