using System.Text.Json;

namespace Syncfusion.AI.Contract;

/// <summary>
/// What the model reads as a tool's result: text, or JSON that is sent as its JSON text. Switch on
/// the sealed subtype.
/// </summary>
/// <seealso cref="ToolModelTextOutput"/>
/// <seealso cref="ToolModelJsonOutput"/>
public abstract record ToolModelOutput
{
    internal ToolModelOutput() { }

    /// <summary>
    /// Makes a text output.
    /// </summary>
    /// <param name="value">
    /// The text the model reads.
    /// </param>
    /// <returns>
    /// The output.
    /// </returns>
    /// <seealso cref="ToolModelOutput"/>
    /// <seealso cref="ToolModelTextOutput"/>
    public static ToolModelOutput Text(string value) => new ToolModelTextOutput(value);

    /// <summary>
    /// Makes a JSON output.
    /// </summary>
    /// <param name="value">
    /// The value, sent as its JSON text.
    /// </param>
    /// <returns>
    /// The output.
    /// </returns>
    /// <seealso cref="ToolModelOutput"/>
    /// <seealso cref="ToolModelJsonOutput"/>
    public static ToolModelOutput Json(JsonElement value) => new ToolModelJsonOutput(value);
}
