using System.Text.Json;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Records a decision on a tool call that required approval.
    /// </summary>
    /// <param name="ToolCallId">
    /// The call that was decided.
    /// </param>
    /// <param name="ToolName">
    /// The tool that was called.
    /// </param>
    /// <param name="Result">
    /// Approved or denied.
    /// </param>
    /// <param name="ExpectedBaseStateHash">
    /// State hash the approval was based on, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="EditedInput">
    /// Replacement tool input chosen by the reviewer, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="DenialReason">
    /// Reason given when the call was denied, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Hunks">
    /// Per-part choices, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ToolReversibility">
    /// Whether the effect can be undone, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="CompensatingToolName">
    /// Tool that undoes the effect, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Reason">
    /// <c>low_confidence</c> when the low-confidence review gate raised the approval, otherwise
    /// <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Confidence">
    /// Lowest field confidence of the document, set with <paramref name="Reason"/>. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <param name="DocumentId">
    /// The low-confidence document the call referred to, set with <paramref name="Reason"/>.
    /// Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="ApprovalRequest"/>
    /// <seealso cref="ApprovalResultKind"/>
    public sealed record ApprovalEvent(
        string ToolCallId,
        string ToolName,
        ApprovalResultKind Result,
        string? ExpectedBaseStateHash = null,
        JsonElement? EditedInput = null,
        string? DenialReason = null,
        [property: JsonConverter(typeof(JsonValueListConverter<ApprovalHunk>))] IReadOnlyList<ApprovalHunk>? Hunks = null,
        [property: JsonPropertyName("toolReversibility")] ToolReversibilityKind? ToolReversibility = null,
        string? CompensatingToolName = null,
        ApprovalReason? Reason = null,
        double? Confidence = null,
        string? DocumentId = null);
}
