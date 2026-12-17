using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Decides, before each tool call runs, whether it runs, waits for a person or is denied: one
/// function for every call (<see cref="ForAll"/>),
/// or a map from tool name to an entry (<see cref="PerTool"/>). It wins over the tool's
/// <c>RequiresApproval</c>; the safety gates (a tainted run,
/// a low-confidence document) come first and cannot be loosened by it.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var turns = new Queue&lt;ModelTurn&gt;([
///     new ModelTurn(ToolCalls: [new ToolCall("c1", "delete_file", """{"name":"a.txt"}""")]),
///     new ModelTurn(Text: "Done."),
/// ]);
/// var tool = ContractTool.Create&lt;FileInput, string&gt;(
///     "delete_file", "Deletes a file.", (input, ct) =&gt; Task.FromResult("deleted"));
/// var runner = new SfRunner(new DelegateProvider
/// {
///     Complete = (messages, tools, ct) =&gt; Task.FromResult(turns.Dequeue()),
/// })
/// {
///     Tools = [tool],
///     ToolApproval = ToolApproval.ForAll(context =&gt; new ValueTask&lt;ToolApprovalStatus?&gt;(
///         ToolApprovalStatus.UserApproval("Deleting needs a person."))),
/// };
///
/// var result = await runner.GenerateAsync("Delete a.txt");
/// Console.WriteLine(result.IsPaused); // True (waiting for a person to approve)
///
/// public sealed record FileInput(string Name);
/// </code>
/// </example>
/// <seealso cref="RunOptions"/>
/// <seealso cref="SfRunner"/>
public sealed class ToolApproval
{
    private ToolApproval(ToolApprovalFunction? function, IReadOnlyDictionary<string, ToolApprovalEntry>? entries)
    {
        Function = function;
        Entries = entries;
    }

    /// <summary>
    /// The function that decides every call, or <c>null</c> for a map.
    /// </summary>
    /// <seealso cref="ToolApproval"/>
    public ToolApprovalFunction? Function { get; }

    /// <summary>
    /// The entries by tool name, or <c>null</c> for a function.
    /// </summary>
    /// <seealso cref="ToolApproval"/>
    /// <seealso cref="ToolApprovalEntry"/>
    public IReadOnlyDictionary<string, ToolApprovalEntry>? Entries { get; }

    /// <summary>
    /// Decides every call with one function.
    /// </summary>
    /// <param name="function">
    /// The function.
    /// </param>
    /// <returns>
    /// The approval.
    /// </returns>
    /// <seealso cref="ToolApproval"/>
    public static ToolApproval ForAll(ToolApprovalFunction function) => new(function ?? throw new ArgumentNullException(nameof(function)), null);

    /// <summary>
    /// Decides by tool name. A tool with no entry is left to <c>RequiresApproval</c>.
    /// </summary>
    /// <param name="entries">
    /// The entries by tool name.
    /// </param>
    /// <returns>
    /// The approval.
    /// </returns>
    /// <seealso cref="ToolApproval"/>
    /// <seealso cref="ToolApprovalEntry"/>
    public static ToolApproval PerTool(IReadOnlyDictionary<string, ToolApprovalEntry> entries) => new(null, entries ?? throw new ArgumentNullException(nameof(entries)));
}
