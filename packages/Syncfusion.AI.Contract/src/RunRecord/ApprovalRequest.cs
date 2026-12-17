using System.Text.Json;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A tool call that is waiting for a person to approve or deny it.
    /// </summary>
    /// <param name="RequestId">
    /// Identifier of the approval request.
    /// </param>
    /// <param name="ToolCallId">
    /// The call that is waiting.
    /// </param>
    /// <param name="ToolName">
    /// The tool that was called.
    /// </param>
    /// <param name="Input">
    /// The tool input to show to the reviewer, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ExpectedBaseStateHash">
    /// State hash the call was based on, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ToolReversibility">
    /// Whether the effect can be undone, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="CompensatingToolName">
    /// Tool that undoes the effect, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="ApprovalEvent"/>
    /// <param name="Reason">
    /// Why approval is needed when the call was not marked for approval, such as low confidence, or
    /// <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Confidence">
    /// The confidence score that triggered the review, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="DocumentId">
    /// The document the confidence score is for, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    public sealed record ApprovalRequest(
        string RequestId,
        string ToolCallId,
        string ToolName,
        JsonElement? Input = null,
        string? ExpectedBaseStateHash = null,
        [property: JsonPropertyName("toolReversibility")] ToolReversibilityKind? ToolReversibility = null,
        string? CompensatingToolName = null,
        ApprovalReason? Reason = null,
        double? Confidence = null,
        string? DocumentId = null);
}
