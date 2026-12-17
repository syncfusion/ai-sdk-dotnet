using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

// ============================================================================
// A2UI v0.9 surface view model, palette enforcement and host bridge
// ============================================================================

/// <summary>
/// The session store that is told the decision of a change review and receives an inline prompt.
/// </summary>
/// <seealso cref="ChangeReviewViewModel"/>
/// <seealso cref="InlinePromptViewModel"/>
public interface IChangeReviewStore
{
    /// <summary>
    /// Sends the user's decision on a tool approval.
    /// </summary>
    /// <param name="decision">
    /// The decision.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <seealso cref="IChangeReviewStore"/>
    Task DecideApprovalAsync(ToolApprovalUserDecision decision, CancellationToken ct = default);
    /// <summary>
    /// Runs a prompt that is not recorded in the conversation. Returns <c>null</c> when the store
    /// cannot run ephemerally.
    /// </summary>
    /// <param name="submission">
    /// The prompt.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <seealso cref="IChangeReviewStore"/>
    Task<RunRecord?> SubmitEphemeralPromptAsync(PromptSubmission submission, CancellationToken ct = default) =>
        Task.FromResult<RunRecord?>(null);
}
