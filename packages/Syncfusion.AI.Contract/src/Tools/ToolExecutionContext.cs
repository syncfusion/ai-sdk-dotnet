using System.Text.Json;

namespace Syncfusion.AI.Contract;

/// <summary>
/// What a tool handler can read about the call it serves: the call id, the run, and the
/// model-visible history.
/// The runner sets <see cref="Current"/> around each handler call, so a handler reads it without a
/// new parameter.
/// </summary>
/// <param name="ToolCallId">
/// The id of the tool call. For a host-initiated tool action, the generated action id.
/// </param>
/// <param name="ToolName">
/// The name of the tool being run.
/// </param>
/// <param name="RunId">
/// The id of the run.
/// </param>
/// <param name="ThreadId">
/// The conversation thread of the run, or <c>null</c>.
/// </param>
/// <param name="Messages">
/// A read-only snapshot of the messages the model saw, up to and including the turn that requested
/// this call, with the tool results already added in the same step. It holds no instructions. Do
/// not forward it to a tool that runs in another process.
/// </param>
/// <param name="Context">
/// This tool's entry of the run's <c>ToolsContext</c>, or <c>null</c> when the run gave the tool
/// none. It is never recorded.
/// </param>
/// <example>
/// <code>
/// var tool = ContractTool.Create&lt;Input, string&gt;("look", "Looks.",
///     (input, context, ct) =&gt;
///         Task.FromResult($"{context.ToolCallId} saw {context.Messages.Count} messages"));
/// </code>
/// </example>
/// <seealso cref="RunMessage"/>
/// <seealso cref="ContractTool"/>
public sealed record ToolExecutionContext(
    string ToolCallId,
    string ToolName,
    string RunId,
    string? ThreadId,
    IReadOnlyList<RunMessage> Messages,
    JsonElement? Context = null)
{
    private static readonly AsyncLocal<ToolExecutionContext?> Slot = new();

    /// <summary>
    /// Set by <see cref="ContractTool"/> when the handler's result had no JSON form. The runner
    /// then warns <c>tool_result_not_serializable</c>.
    /// </summary>
    /// <seealso cref="ToolExecutionContext"/>
    public bool HasUnserializableResult { get; internal set; }

    /// <summary>
    /// Set by <see cref="ContractTool"/> to the JSON of a handler result that is not a string. The
    /// runner puts it on the <c>tool.result</c> update as <c>value</c>.
    /// </summary>
    /// <seealso cref="ToolExecutionContext"/>
    public string? ResultValueJson { get; internal set; }

    /// <summary>
    /// Gets the tool context in the current asynchronous flow, or <c>null</c> when none is in
    /// scope.
    /// </summary>
    /// <seealso cref="Enter(ToolExecutionContext)"/>
    public static ToolExecutionContext? Current => Slot.Value;

    /// <summary>
    /// Makes the given context available to a tool handler in the current asynchronous flow.
    /// Dispose nested scopes in last-in, first-out order.
    /// </summary>
    /// <param name="context">
    /// The tool call context.
    /// </param>
    /// <returns>
    /// The scope that restores the previous context when disposed.
    /// </returns>
    /// <seealso cref="Current"/>
    public static IDisposable Enter(ToolExecutionContext context)
    {
        var previous = Slot.Value;
        Slot.Value = context;
        return new Restore(previous);
    }

    private sealed class Restore(ToolExecutionContext? previous) : IDisposable
    {
        public void Dispose() => Slot.Value = previous;
    }
}
