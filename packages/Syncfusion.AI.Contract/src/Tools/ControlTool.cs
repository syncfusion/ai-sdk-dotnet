namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A tool that a UI control exposes, with the handler that runs it.
    /// </summary>
    /// <param name="Declaration">
    /// The tool declaration the model sees.
    /// </param>
    /// <param name="Handler">
    /// Runs the tool. It takes the call's JSON arguments and a cancellation token, and returns the
    /// result text.
    /// </param>
    /// <seealso cref="IControlToolProvider"/>
    public sealed record ControlTool(
        ToolDeclaration Declaration,
        Func<string, CancellationToken, Task<string>> Handler);
}
