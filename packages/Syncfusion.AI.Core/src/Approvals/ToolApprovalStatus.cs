using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The answer of a tool approval function or map entry.
/// </summary>
/// <param name="Kind">
/// What happens to the call.
/// </param>
/// <param name="Reason">
/// Text for the model (on a denial) or the person (on a request), or <c>null</c>.
/// </param>
/// <seealso cref="ToolApprovalKind"/>
/// <seealso cref="ToolApprovalEntry"/>
public sealed record ToolApprovalStatus(ToolApprovalKind Kind, string? Reason = null)
{
    /// <summary>
    /// No opinion.
    /// </summary>
    /// <seealso cref="ToolApprovalStatus"/>
    /// <seealso cref="ToolApprovalKind"/>
    public static ToolApprovalStatus NotApplicable { get; } = new(ToolApprovalKind.NotApplicable);

    /// <summary>
    /// Run the tool.
    /// </summary>
    /// <seealso cref="ToolApprovalStatus"/>
    /// <seealso cref="ToolApprovalKind"/>
    public static ToolApprovalStatus Approved { get; } = new(ToolApprovalKind.Approved);

    /// <summary>
    /// Refuse the call.
    /// </summary>
    /// <param name="reason">
    /// Why, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The status.
    /// </returns>
    /// <seealso cref="ToolApprovalStatus"/>
    /// <seealso cref="ToolApprovalKind"/>
    public static ToolApprovalStatus Denied(string? reason = null) => new(ToolApprovalKind.Denied, reason);

    /// <summary>
    /// Ask a person.
    /// </summary>
    /// <param name="reason">
    /// Why, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The status.
    /// </returns>
    /// <seealso cref="ToolApprovalStatus"/>
    /// <seealso cref="ToolApprovalKind"/>
    public static ToolApprovalStatus UserApproval(string? reason = null) => new(ToolApprovalKind.UserApproval, reason);
}
