namespace Syncfusion.AI.Contract;

/// <summary>
/// A text output.
/// </summary>
/// <param name="Value">
/// The text the model reads.
/// </param>
/// <seealso cref="ToolModelOutput"/>
public sealed record ToolModelTextOutput(string Value) : ToolModelOutput;
