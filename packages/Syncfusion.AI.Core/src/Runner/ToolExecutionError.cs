using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The handler failed.
/// </summary>
/// <param name="Error">
/// The error the call ended with.
/// </param>
/// <seealso cref="ToolExecutionOutput"/>
public sealed record ToolExecutionError(AIException Error) : ToolExecutionOutput;
