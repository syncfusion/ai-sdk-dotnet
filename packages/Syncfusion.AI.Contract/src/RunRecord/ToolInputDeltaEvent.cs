namespace Syncfusion.AI.Contract;

/// <summary>
/// A piece of the arguments of a tool call.
/// </summary>
/// <param name="Id">
/// The id of the tool call.
/// </param>
/// <param name="Delta">
/// The piece of the argument text.
/// </param>
/// <seealso cref="RunEvent"/>
public sealed record ToolInputDeltaEvent(string Id, string Delta) : RunEvent;
