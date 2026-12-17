using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The handler returned.
/// </summary>
/// <param name="Output">
/// What the tool returned, as text.
/// </param>
/// <seealso cref="Output"/>
/// <seealso cref="ToolExecutionOutput"/>
public sealed record ToolExecutionResult(string Output) : ToolExecutionOutput;
