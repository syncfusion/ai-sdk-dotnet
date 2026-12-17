using System.Text.Json;

namespace Syncfusion.AI.Contract;

/// <summary>
/// A JSON output.
/// </summary>
/// <param name="Value">
/// The value, sent as its JSON text.
/// </param>
/// <seealso cref="ToolModelOutput"/>
public sealed record ToolModelJsonOutput(JsonElement Value) : ToolModelOutput;
