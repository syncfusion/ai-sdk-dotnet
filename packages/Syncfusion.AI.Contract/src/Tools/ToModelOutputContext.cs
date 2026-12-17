using System.Text.Json;

namespace Syncfusion.AI.Contract;

/// <summary>
/// What a <c>ToModelOutput</c> function receives.
/// </summary>
/// <param name="ToolCallId">
/// The id of the call.
/// </param>
/// <param name="Input">
/// The input the handler got.
/// </param>
/// <param name="Output">
/// What the handler returned, as text.
/// </param>
/// <param name="Value">
/// What the handler returned as JSON, when it was not a string; otherwise <c>null</c>.
/// </param>
/// <seealso cref="ToolModelOutput"/>
public sealed record ToModelOutputContext(string ToolCallId, JsonElement Input, string Output, JsonElement? Value = null);
