namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The accept or reject choice for one part of a multi-part change.
    /// </summary>
    /// <param name="Id">
    /// Identifier of the part.
    /// </param>
    /// <param name="IsAccepted">
    /// <c>true</c> if the reviewer accepted this part.
    /// </param>
    /// <param name="Label">
    /// Display label, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="ApprovalEvent"/>
    public sealed record ApprovalHunk(
[property: System.Text.Json.Serialization.JsonPropertyName("hunkId")] string Id,
[property: System.Text.Json.Serialization.JsonPropertyName("accepted")] bool IsAccepted,
        string? Label = null);
}
