namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>tool.input.delta</c>.
/// </summary>
/// <param name="Id">
/// The id of the call.
/// </param>
/// <param name="Delta">
/// A piece of the argument text.
/// </param>
/// <seealso cref="RunUpdatePayload"/>
public sealed record ToolInputDeltaPayload(string Id, string Delta) : RunUpdatePayload;
