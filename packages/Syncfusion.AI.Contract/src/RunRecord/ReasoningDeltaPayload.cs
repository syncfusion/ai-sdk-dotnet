namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>reasoning.delta</c>.
/// </summary>
/// <param name="Id">
/// The id of the reasoning block.
/// </param>
/// <param name="Text">
/// A piece of the reasoning.
/// </param>
/// <seealso cref="RunUpdatePayload"/>
public sealed record ReasoningDeltaPayload(string Id, string Text) : RunUpdatePayload;
