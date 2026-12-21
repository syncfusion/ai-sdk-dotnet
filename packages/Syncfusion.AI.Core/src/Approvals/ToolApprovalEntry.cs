using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// One entry of a per-tool <see cref="ToolApproval"/>: a fixed status, or a function of the call's
/// input.
/// </summary>
/// <seealso cref="ToolApproval"/>
public sealed record ToolApprovalEntry
{
    private ToolApprovalEntry(ToolApprovalStatus? status, ToolApprovalEntryFunction? function)
    {
        Status = status;
        Function = function;
    }

    /// <summary>
    /// The fixed status, when the entry has one.
    /// </summary>
    /// <seealso cref="ToolApprovalEntry"/>
    /// <seealso cref="ToolApprovalStatus"/>
    public ToolApprovalStatus? Status { get; }

    /// <summary>
    /// The function, when the entry has one.
    /// </summary>
    /// <seealso cref="ToolApprovalEntry"/>
    public ToolApprovalEntryFunction? Function { get; }

    /// <summary>
    /// Makes an entry with a fixed status.
    /// </summary>
    /// <param name="status">
    /// The status.
    /// </param>
    /// <returns>
    /// The entry.
    /// </returns>
    /// <seealso cref="ToolApprovalEntry"/>
    /// <seealso cref="ToolApprovalStatus"/>
    public static ToolApprovalEntry Of(ToolApprovalStatus? status) => new(status, null);

    /// <summary>
    /// Makes an entry that decides from the call's input.
    /// </summary>
    /// <param name="function">
    /// The function.
    /// </param>
    /// <returns>
    /// The entry.
    /// </returns>
    /// <seealso cref="ToolApprovalEntry"/>
    public static ToolApprovalEntry Of(ToolApprovalEntryFunction function) => new(null, function ?? throw new ArgumentNullException(nameof(function)));
}
