namespace Syncfusion.AI.Contract;

/// <summary>
/// Whether a tool call needs a person's approval before it runs.
/// </summary>
/// <seealso cref="ContractTool"/>
public enum ApprovalRequirement
{
    /// <summary>
    /// The tool runs without asking a person.
    /// </summary>
    /// <seealso cref="ApprovalRequirement"/>
    NotRequired,

    /// <summary>
    /// A person must approve each call.
    /// </summary>
    /// <seealso cref="ApprovalRequirement"/>
    Required,
}
