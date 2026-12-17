using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The decision on one tool call of a paused run, for
/// <see cref="SfRunner.ResumeAsync(ResumeRequest, RunOptions?, CancellationToken)"/> and
/// <see cref="SfRunner.ResumeStream(ResumeRequest, RunOptions?, CancellationToken)"/>.
/// </summary>
/// <param name="RunId">
/// The paused run.
/// </param>
/// <param name="ToolCallId">
/// The call waiting for a decision.
/// </param>
/// <param name="IsApproved">
/// <c>true</c> to run the tool; <c>false</c> to deny it.
/// </param>
/// <param name="Reason">
/// Why the call was denied. The model reads it in the denied tool message. Default: <c>null</c>.
/// </param>
/// <param name="ApproverIdentity">
/// The user who decided, to check that the approver may approve. Default: <c>null</c>.
/// </param>
/// <param name="EditedInput">
/// Replacement tool arguments chosen by the approver. Default: <c>null</c>.
/// </param>
/// <param name="Hunks">
/// Per-part choices for a multi-part change. Default: <c>null</c>.
/// </param>
/// <seealso cref="SfRunner"/>
public sealed record ResumeRequest(
    string RunId,
    string ToolCallId,
    [property: System.Text.Json.Serialization.JsonPropertyName("approved")] bool IsApproved,
    string? Reason = null,
    TenantIdentityContext? ApproverIdentity = null,
    JsonElement? EditedInput = null,
    IReadOnlyList<ApprovalHunk>? Hunks = null);
