using System.Text.Json;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Core;

/// <summary>
/// A JSON value taken from a partial or element update. It can still change and can be missing
/// parts, so it must not drive side effects.
/// </summary>
/// <param name="Node">
/// The value, with open strings, arrays and objects closed where the text stopped, or <c>null</c>
/// for a JSON null.
/// </param>
/// <param name="Element">
/// The same value as a <c>JsonElement</c>. Passing it as tool input is refused with
/// <c>structured.partial_not_allowed</c>.
/// </param>
/// <param name="IsComplete">
/// <c>true</c> when the closing token of the value has arrived.
/// </param>
/// <param name="CompletePaths">
/// The RFC 6901 JSON pointers whose values are complete, in completion order, children before their
/// container. The root is the empty string.
/// </param>
/// <seealso cref="StructuredPartialUpdate"/>
/// <seealso cref="StructuredElementUpdate"/>
public sealed record StructuredPartialJson(JsonNode? Node, JsonElement Element, bool IsComplete, IReadOnlyList<string> CompletePaths);
