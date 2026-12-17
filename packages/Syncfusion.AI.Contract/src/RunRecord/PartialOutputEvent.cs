namespace Syncfusion.AI.Contract;

/// <summary>
/// A snapshot of the structured answer so far, from a run whose output is an object or an array.
/// The value is untrusted: it can change and can be missing parts.
/// </summary>
/// <param name="Attempt">
/// 1 for the first answer, 2 for the repair turn.
/// </param>
/// <param name="AfterChunk">
/// How many text pieces of this attempt had arrived.
/// </param>
/// <param name="Value">
/// The snapshot, with open structures closed.
/// </param>
/// <param name="CompletePaths">
/// The RFC 6901 pointers whose values are complete, in completion order. The root is the empty
/// string.
/// </param>
/// <seealso cref="RunEvent"/>
/// <seealso cref="ElementEvent"/>
public sealed record PartialOutputEvent(int Attempt, int AfterChunk, System.Text.Json.JsonElement Value, IReadOnlyList<string> CompletePaths) : RunEvent;
