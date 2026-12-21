using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// What a tool approval decides for one call.
/// </summary>
/// <seealso cref="ToolApprovalStatus"/>
public enum ToolApprovalKind
{
    /// <summary>
    /// No opinion: <c>RequiresApproval</c> decides. The same as returning <c>null</c>.
    /// </summary>
    /// <seealso cref="ToolApprovalKind"/>
    /// <seealso cref="ToolApprovalStatus"/>
    NotApplicable,

    /// <summary>
    /// Run the tool without asking, even when <c>RequiresApproval</c> is set. The safety gates
    /// still apply.
    /// </summary>
    /// <seealso cref="ToolApprovalKind"/>
    /// <seealso cref="ToolApprovalStatus"/>
    Approved,

    /// <summary>
    /// Do not run the tool. The model reads <c>Tool execution denied.</c>.
    /// </summary>
    /// <seealso cref="ToolApprovalKind"/>
    /// <seealso cref="ToolApprovalStatus"/>
    Denied,

    /// <summary>
    /// Pause the run until a person decides.
    /// </summary>
    /// <seealso cref="ToolApprovalKind"/>
    /// <seealso cref="ToolApprovalStatus"/>
    UserApproval,
}
