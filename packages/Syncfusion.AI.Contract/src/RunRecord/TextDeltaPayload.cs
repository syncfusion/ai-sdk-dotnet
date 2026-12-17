namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>text.delta</c>.
/// </summary>
/// <param name="Text">
/// A piece of the answer, or <c>null</c>.
/// </param>
/// <param name="Reasoning">
/// The whole reasoning of a turn whose reasoning was not streamed, or <c>null</c>.
/// </param>
/// <seealso cref="RunUpdatePayload"/>
public sealed record TextDeltaPayload(string? Text, string? Reasoning) : RunUpdatePayload;
