using System.Text.Json.Nodes;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// One operation of an RFC 6902 JSON Patch.
    /// </summary>
    /// <param name="Op">
    /// Operation name: <c>add</c>, <c>remove</c>, <c>replace</c>, <c>move</c>, <c>copy</c> or
    /// <c>test</c>.
    /// </param>
    /// <param name="Path">
    /// JSON Pointer to the target location.
    /// </param>
    /// <param name="From">
    /// Source pointer for <c>move</c> and <c>copy</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Value">
    /// Value for <c>add</c>, <c>replace</c> and <c>test</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="JsonPatch"/>
    public sealed record JsonPatchOperation(
        string Op,
        string Path,
        string? From = null,
        JsonNode? Value = null);
}
