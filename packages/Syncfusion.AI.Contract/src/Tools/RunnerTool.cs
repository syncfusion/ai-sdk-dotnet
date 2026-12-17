namespace Syncfusion.AI.Contract;

/// <summary>
/// A tool as the runner holds it: the declaration the model sees, and the function that runs a
/// call.
/// </summary>
/// <param name="Declaration">
/// What the model is told about the tool.
/// </param>
/// <param name="Handler">
/// Runs the tool with the model's JSON arguments and returns the result text.
/// </param>
/// <seealso cref="ContractTool"/>
public sealed record RunnerTool(ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler);
