using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// The three versions involved when a proposed change meets a document that changed in the
/// meantime.
/// </summary>
/// <param name="ExpectedBaseStateHash">
/// The state hash the agent based its change on.
/// </param>
/// <param name="CurrentStateHash">
/// The state hash the document has now.
/// </param>
/// <param name="IsDirtyEditorLocked">
/// <c>true</c> if the user is editing, so the change cannot be applied.
/// </param>
/// <param name="BaseState">
/// The state the agent started from, or <c>null</c>.
/// </param>
/// <param name="CurrentUserState">
/// The state the user has now, or <c>null</c>.
/// </param>
/// <param name="ProposedAgentState">
/// The state the agent proposes, or <c>null</c>.
/// </param>
/// <param name="ResolutionChoice">
/// The reviewer's choice, <c>KeepUser</c> or <c>AcceptAgent</c>, or <c>null</c> if unresolved.
/// </param>
/// <seealso cref="ChangeReviewViewModel"/>
public sealed record ChangeReviewConflictState(
    string ExpectedBaseStateHash,
    string CurrentStateHash,
    bool IsDirtyEditorLocked,
    object? BaseState = null,
    object? CurrentUserState = null,
    object? ProposedAgentState = null,
    string? ResolutionChoice = null);
