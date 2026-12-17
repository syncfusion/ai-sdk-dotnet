namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A request from the model to run a tool.
    /// </summary>
    /// <param name="Id">
    /// Identifier that links the call to its result.
    /// </param>
    /// <param name="Name">
    /// Name of the tool to run.
    /// </param>
    /// <param name="InputJson">
    /// Tool arguments as a JSON string.
    /// </param>
    /// <seealso cref="ToolDeclaration"/>
    public sealed record ToolCall(string Id, string Name, string InputJson);
}
