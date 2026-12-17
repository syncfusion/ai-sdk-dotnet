using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// How a tool call ended, as <c>OnToolExecutionEnd</c> sees it. Switch on the sealed subtype.
/// </summary>
/// <seealso cref="ToolExecutionResult"/>
/// <seealso cref="ToolExecutionError"/>
/// <seealso cref="ToolExecutionEndEvent"/>
public abstract record ToolExecutionOutput
{
    internal ToolExecutionOutput() { }
}
