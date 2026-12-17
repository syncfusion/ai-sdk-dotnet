namespace Syncfusion.AI.Contract;

/// <summary>
/// Turns a handler's result into what the model reads, in place of the default serialization. A
/// throw is a tool error <c>tool.handler_failed</c>.
/// </summary>
/// <param name="context">
/// The call id, input and result.
/// </param>
/// <returns>
/// The text or JSON the model reads.
/// </returns>
public delegate ValueTask<ToolModelOutput> ToModelOutput(ToModelOutputContext context);
