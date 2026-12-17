using System.Text.Json;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A person's decision on a tool approval request, sent from the UI.
    /// </summary>
    /// <param name="RunId">
    /// The paused run.
    /// </param>
    /// <param name="ToolCallId">
    /// The call that was decided.
    /// </param>
    /// <param name="IsApproved">
    /// <c>true</c> to approve; <c>false</c> to deny.
    /// </param>
    /// <param name="EditedArguments">
    /// Replacement arguments chosen by the reviewer, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="DenialReason">
    /// Reason given for a denial, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Hunks">
    /// Per-part choices, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="ApprovalEvent"/>
    public sealed record ToolApprovalUserDecision(
        string RunId,
        string ToolCallId,
        bool IsApproved,
        JsonElement? EditedArguments = null,
        string? DenialReason = null,
        IReadOnlyList<ApprovalHunk>? Hunks = null);
}
