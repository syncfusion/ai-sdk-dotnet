namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>reasoning.start</c> and <c>reasoning.end</c>.
/// </summary>
/// <param name="Id">
/// The id of the reasoning block.
/// </param>
/// <seealso cref="RunUpdatePayload"/>
public sealed record ReasoningBlockPayload(string Id) : RunUpdatePayload;
