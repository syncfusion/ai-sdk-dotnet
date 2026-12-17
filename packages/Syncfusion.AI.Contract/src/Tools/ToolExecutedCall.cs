namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A tool call that a framework, such as an <c>Microsoft.Extensions.AI.IChatClient</c> that
    /// invokes its own functions,
    /// already ran. The runner records the call and its output and never runs it again. Approval
    /// and authorization do not apply to it.
    /// </summary>
    /// <param name="Call">
    /// The call.
    /// </param>
    /// <param name="Output">
    /// The tool's output as text, or the error text when <paramref name="IsFailed"/> is
    /// <c>true</c>.
    /// </param>
    /// <param name="IsFailed">
    /// <c>true</c> when the tool threw. Defaults to <c>false</c>.
    /// </param>
    /// <seealso cref="ToolCall"/>
    /// <seealso cref="ModelTurn"/>
    public sealed record ToolExecutedCall(ToolCall Call, string Output, bool IsFailed = false);
}
