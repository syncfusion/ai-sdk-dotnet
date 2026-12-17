namespace Syncfusion.AI.Contract;

/// <summary>
/// One finished item of an array property of the structured answer. Emitted before the
/// <see cref="PartialOutputEvent"/> of the same step. The value is untrusted until the run ends.
/// </summary>
/// <param name="Attempt">
/// 1 for the first answer, 2 for the repair turn.
/// </param>
/// <param name="AfterChunk">
/// How many text pieces of this attempt had arrived.
/// </param>
/// <param name="Path">
/// The RFC 6901 pointer of the array property, such as <c>/invoices</c>.
/// </param>
/// <param name="Index">
/// The position of the item in the array.
/// </param>
/// <param name="Value">
/// The item.
/// </param>
/// <seealso cref="RunEvent"/>
/// <seealso cref="PartialOutputEvent"/>
public sealed record ElementEvent(int Attempt, int AfterChunk, string Path, int Index, System.Text.Json.JsonElement Value) : RunEvent;
