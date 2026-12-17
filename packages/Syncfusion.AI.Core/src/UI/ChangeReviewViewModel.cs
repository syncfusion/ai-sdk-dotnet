using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// The model behind a change review screen: it holds the proposed changes, tracks which ones are
/// accepted, and applies them.
/// </summary>
/// <remarks>
/// If the document changed after the agent made its proposal, or the user is editing, the review
/// starts in a conflict
/// state and nothing is applied until the reviewer resolves it with
/// <see cref="ResolveThreeWayConflict"/>.
/// </remarks>
/// <example>
/// <code>
/// var review = ChangeReviewViewModel.FromUnifiedPatch(patchText,
///     new ChangeReviewOptions { RunId = run.Id, ToolCallId = "call-1" });
/// review.AcceptAll();
/// bool applied = await review.ApplySelectedAsync();
/// </code>
/// </example>
/// <seealso cref="ChangeReviewHunk"/>
public sealed class ChangeReviewViewModel
{
    private readonly List<ChangeReviewHunk> _hunks;
    private readonly Func<IReadOnlyList<ChangeReviewHunk>, CancellationToken, Task>? _onApplyAccepted;
    private readonly IChangeReviewStore? _controller;

    /// <summary>
    /// Creates a review.
    /// </summary>
    /// <param name="kind">
    /// The kind of content.
    /// </param>
    /// <param name="hunks">
    /// The proposed changes.
    /// </param>
    /// <param name="settings">
    /// The run, state hashes, conflict states and callbacks, or <c>null</c> for none.
    /// </param>
    /// <seealso cref="ChangeReviewKind"/>
    /// <seealso cref="ChangeReviewHunk"/>
    /// <seealso cref="ChangeReviewOptions"/>
    public ChangeReviewViewModel(ChangeReviewKind kind, IEnumerable<ChangeReviewHunk> hunks, ChangeReviewOptions? settings = null)
    {
        settings ??= new ChangeReviewOptions();
        var isDirtyEditorLocked = settings.EditorLock == EditorLockState.Locked;
        Kind = kind;
        _hunks = (hunks ?? []).ToList();
        RunId = settings.RunId;
        ToolCallId = settings.ToolCallId;
        ToolName = settings.ToolName;
        ExpectedBaseStateHash = settings.ExpectedBaseStateHash;
        CurrentStateHash = settings.CurrentStateHash ?? settings.ExpectedBaseStateHash;
        IsDirtyEditorLocked = isDirtyEditorLocked;
        _onApplyAccepted = settings.OnApplyAccepted;
        _controller = settings.Controller;

        var hashMismatch = !string.IsNullOrEmpty(ExpectedBaseStateHash)
            && !string.IsNullOrEmpty(CurrentStateHash)
            && !string.Equals(ExpectedBaseStateHash, CurrentStateHash, StringComparison.Ordinal);

        if (hashMismatch || isDirtyEditorLocked)
        {
            ConflictState = new ChangeReviewConflictState(
                ExpectedBaseStateHash ?? "sha256:base",
                CurrentStateHash ?? "sha256:current",
                isDirtyEditorLocked,
                settings.BaseState,
                settings.CurrentUserState,
                settings.ProposedAgentState);
        }
    }

    /// <summary>
    /// Gets the kind of content.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    /// <seealso cref="ChangeReviewKind"/>
    public ChangeReviewKind Kind { get; }
    /// <summary>
    /// Gets the run, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public string? RunId { get; }
    /// <summary>
    /// Gets the tool call that proposed the change, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public string? ToolCallId { get; }
    /// <summary>
    /// Gets the tool, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public string? ToolName { get; }
    /// <summary>
    /// Gets the state hash the change is based on, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public string? ExpectedBaseStateHash { get; }
    /// <summary>
    /// Gets the current state hash, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public string? CurrentStateHash { get; private set; }
    /// <summary>
    /// Gets whether the user is editing, which blocks applying the change.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public bool IsDirtyEditorLocked { get; private set; }
    /// <summary>
    /// Gets the conflict, or <c>null</c> if the change applies cleanly.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    /// <seealso cref="ChangeReviewConflictState"/>
    public ChangeReviewConflictState? ConflictState { get; private set; }
    /// <summary>
    /// Gets whether there is a conflict that is not yet resolved.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public bool IsStaleConflict => ConflictState is not null && ConflictState.ResolutionChoice is null;
    /// <summary>
    /// Gets whether an accepted change still holds a redaction marker (such as
    /// <c>[REDACTED:EMAIL]</c>) from masked tool output. Applying it would write the marker into
    /// the document.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public bool HasRedactedAcceptedChange => _hunks.Any(h => h.IsAccepted && RedactionMarker.IsMatch(h.NewText ?? ""));
    private static readonly System.Text.RegularExpressions.Regex RedactionMarker = new(@"\[REDACTED(?::[^\]]+)?\]");
    /// <summary>
    /// Gets the proposed changes.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    /// <seealso cref="ChangeReviewHunk"/>
    public IReadOnlyList<ChangeReviewHunk> Hunks => _hunks;
    /// <summary>
    /// Gets the number of proposed changes.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public int TotalCount => _hunks.Count;
    /// <summary>
    /// Gets the number of changes that are accepted.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public int AcceptedCount => _hunks.Count(h => h.IsAccepted);
    /// <summary>
    /// Gets the label for the apply button, for example <c>Apply Selected (2/5)</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public string ApplySummaryLabel => $"Apply Selected ({AcceptedCount}/{TotalCount})";

    /// <summary>
    /// Creates a review of table cell changes.
    /// </summary>
    /// <param name="changes">
    /// The changes.
    /// </param>
    /// <param name="settings">
    /// The run, state hashes and callbacks, or <c>null</c> for none. Its
    /// <see cref="ChangeReviewOptions.OnApplyTabular"/> applies the accepted cell changes.
    /// </param>
    /// <returns>
    /// The review, with one change per cell.
    /// </returns>
    /// <seealso cref="ChangeReviewViewModel"/>
    /// <seealso cref="ChangeReviewCellChange"/>
    /// <seealso cref="ChangeReviewOptions"/>
    public static ChangeReviewViewModel FromTabularChanges(IEnumerable<ChangeReviewCellChange> changes, ChangeReviewOptions? settings = null)
    {
        settings ??= new ChangeReviewOptions();
        var onApplyTabular = settings.OnApplyTabular;
        var hunks = (changes ?? []).Select(c => new ChangeReviewHunk(
            c.RowKey,
            $"{c.RowKey}.{c.ColumnName}: {c.OldFormula ?? c.OldValue} -> {c.NewFormula ?? c.NewValue}",
            IsAccepted: true,
            TabularChange: c)).ToList();

        return new ChangeReviewViewModel(
            ChangeReviewKind.Tabular,
            hunks,
            new ChangeReviewOptions
            {
                RunId = settings.RunId,
                ToolCallId = settings.ToolCallId,
                ToolName = settings.ToolName,
                ExpectedBaseStateHash = settings.ExpectedBaseStateHash,
                CurrentStateHash = settings.CurrentStateHash,
                EditorLock = settings.EditorLock,
                OnApplyAccepted = onApplyTabular is null
                    ? null
                    : (acceptedHunks, ct) => onApplyTabular(acceptedHunks.Where(h => h.TabularChange is not null).Select(h => h.TabularChange!).ToList(), ct),
                Controller = settings.Controller,
            });
    }

    /// <summary>
    /// Creates a review from a unified diff.
    /// </summary>
    /// <param name="unifiedPatch">
    /// The diff text.
    /// </param>
    /// <param name="settings">
    /// The run, state hashes and editor lock, or <c>null</c> for none.
    /// </param>
    /// <returns>
    /// The review, with one change per diff hunk.
    /// </returns>
    /// <seealso cref="ChangeReviewViewModel"/>
    /// <seealso cref="ChangeReviewOptions"/>
    public static ChangeReviewViewModel FromUnifiedPatch(string unifiedPatch, ChangeReviewOptions? settings = null)
    {
        var lines = (unifiedPatch ?? "").Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var hunks = new List<ChangeReviewHunk>();
        var currentOld = new List<string>();
        var currentNew = new List<string>();
        string? currentHeader = null;
        var hunkIdx = 0;

        void FlushHunk()
        {
            if (currentHeader is null && currentOld.Count == 0 && currentNew.Count == 0)
                return;
            hunkIdx++;
            hunks.Add(new ChangeReviewHunk(
                $"hunk-{hunkIdx}",
                currentHeader ?? $"@@ hunk {hunkIdx} @@",
                IsAccepted: true,
                OldText: string.Join('\n', currentOld),
                NewText: string.Join('\n', currentNew)));
            currentOld.Clear();
            currentNew.Clear();
            currentHeader = null;
        }

        foreach (var line in lines)
        {
            if (line.StartsWith("@@ ", StringComparison.Ordinal))
            {
                FlushHunk();
                currentHeader = line;
            }
            else if (currentHeader is null && (line.StartsWith("--- ", StringComparison.Ordinal) || line.StartsWith("+++ ", StringComparison.Ordinal) || line.StartsWith("diff ", StringComparison.Ordinal) || line.StartsWith("index ", StringComparison.Ordinal)))
            {
                continue;
            }
            else if (line.StartsWith("\\ No newline", StringComparison.Ordinal))
            {
                continue;
            }
            else if (line.StartsWith('+'))
            {
                currentNew.Add(line[1..]);
            }
            else if (line.StartsWith('-'))
            {
                currentOld.Add(line[1..]);
            }
            else if (currentHeader is not null)
            {
                var ctx = line.Length > 0 && line[0] == ' ' ? line[1..] : line;
                currentOld.Add(ctx);
                currentNew.Add(ctx);
            }
        }
        FlushHunk();

        return new ChangeReviewViewModel(ChangeReviewKind.Text, hunks, settings);
    }

    /// <summary>
    /// Counts the added and removed lines of a unified diff.
    /// </summary>
    /// <param name="unifiedPatch">
    /// The diff text, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The number of added lines and removed lines.
    /// </returns>
    /// <seealso cref="ChangeReviewViewModel"/>
    /// <seealso cref="ChangeReviewDiffStats"/>
    public static ChangeReviewDiffStats ComputeDiffStats(string? unifiedPatch)
    {
        var added = 0;
        var removed = 0;
        var inHunk = false;
        foreach (var line in (unifiedPatch ?? "").Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (line.StartsWith("@@ ", StringComparison.Ordinal))
            {
                inHunk = true;
            }
            else if (!inHunk && (line.StartsWith("--- ", StringComparison.Ordinal) || line.StartsWith("+++ ", StringComparison.Ordinal)))
            {
                continue;
            }
            else if (line.StartsWith('+'))
            {
                added++;
            }
            else if (line.StartsWith('-'))
            {
                removed++;
            }
        }
        return new ChangeReviewDiffStats(added, removed);
    }

    /// <summary>
    /// Accepts or rejects one change.
    /// </summary>
    /// <param name="hunkId">
    /// The change.
    /// </param>
    /// <param name="decision">
    /// <c>Approved</c> to accept; <c>Denied</c> to
    /// reject.
    /// </param>
    /// <seealso cref="ChangeReviewViewModel"/>
    public void SetHunkDecision(string hunkId, ApprovalDecision decision)
    {
        for (var i = 0; i < _hunks.Count; i++)
        {
            if (string.Equals(_hunks[i].Id, hunkId, StringComparison.Ordinal))
                _hunks[i] = _hunks[i] with { IsAccepted = decision == ApprovalDecision.Approved };
        }
    }

    /// <summary>
    /// Accepts every change.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public void AcceptAll()
    {
        for (var i = 0; i < _hunks.Count; i++)
            _hunks[i] = _hunks[i] with { IsAccepted = true };
    }

    /// <summary>
    /// Rejects every change.
    /// </summary>
    /// <seealso cref="ChangeReviewViewModel"/>
    public void RejectAll()
    {
        for (var i = 0; i < _hunks.Count; i++)
            _hunks[i] = _hunks[i] with { IsAccepted = false };
    }

    /// <summary>
    /// Updates the target's current state and recomputes the 3-way conflict.
    /// <paramref name="currentText"/> is hashed with
    /// SHA-256 the same way the base was stamped. A changed hash, or an editor being typed in,
    /// makes the review a conflict;
    /// a new conflict has no resolution yet.
    /// </summary>
    /// <param name="currentText">
    /// The target's text now, or <c>null</c> to keep the current hash.
    /// </param>
    /// <param name="editorLock">
    /// Whether the user is editing the target right now.
    /// </param>
    /// <seealso cref="ChangeReviewViewModel"/>
    /// <seealso cref="EditorLockState"/>
    public void UpdateCurrentState(string? currentText = null, EditorLockState editorLock = EditorLockState.Unlocked)
    {
        var isDirtyEditorLocked = editorLock == EditorLockState.Locked;
        if (currentText is not null) CurrentStateHash = StateHash(currentText);
        IsDirtyEditorLocked = isDirtyEditorLocked;
        var hashMismatch = !string.IsNullOrEmpty(ExpectedBaseStateHash)
            && !string.IsNullOrEmpty(CurrentStateHash)
            && !string.Equals(ExpectedBaseStateHash, CurrentStateHash, StringComparison.Ordinal);
        if (!hashMismatch && !isDirtyEditorLocked)
        {
            ConflictState = null;
            return;
        }
        var previous = ConflictState;
        ConflictState = new ChangeReviewConflictState(
            ExpectedBaseStateHash ?? "sha256:base",
            CurrentStateHash ?? "sha256:current",
            isDirtyEditorLocked,
            previous?.BaseState,
            previous?.CurrentUserState,
            previous?.ProposedAgentState,
            ResolutionChoice: null);
    }

    /// <summary>
    /// The change review state hash: <c>sha256:</c> plus the lowercase hex SHA-256 of the exact
    /// UTF-8
    /// text.
    /// </summary>
    internal static string StateHash(string text) =>
        "sha256:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    /// <summary>
    /// Resolves a conflict.
    /// </summary>
    /// <param name="resolutionChoice">
    /// <c>KeepUser</c> rejects all changes; <c>AcceptAgent</c> accepts all of them. The conflict is
    /// marked as resolved either way.
    /// </param>
    /// <seealso cref="ChangeReviewViewModel"/>
    public void ResolveThreeWayConflict(string resolutionChoice)
    {
        if (ConflictState is null) return;
        if (string.Equals(resolutionChoice, "KeepUser", StringComparison.OrdinalIgnoreCase))
        {
            RejectAll();
        }
        else if (string.Equals(resolutionChoice, "AcceptAgent", StringComparison.OrdinalIgnoreCase))
        {
            AcceptAll();
        }
        IsDirtyEditorLocked = false;
        ConflictState = ConflictState with { ResolutionChoice = resolutionChoice };
    }

    /// <summary>
    /// Builds the per-change decisions to send with an approval.
    /// </summary>
    /// <returns>
    /// One decision for each change.
    /// </returns>
    /// <seealso cref="ChangeReviewViewModel"/>
    public IReadOnlyList<ApprovalHunk> BuildApprovalHunks() =>
        _hunks.Select(h => new ApprovalHunk(h.Id, h.IsAccepted)).ToList();

    /// <summary>
    /// Builds the edited tool input that contains only the accepted changes.
    /// </summary>
    /// <returns>
    /// The input as JSON.
    /// </returns>
    /// <seealso cref="ChangeReviewViewModel"/>
    public JsonElement BuildFilteredEditedInput()
    {
        var accepted = _hunks.Where(h => h.IsAccepted).ToList();
        if (Kind == ChangeReviewKind.Tabular)
        {
            var changes = accepted.Where(h => h.TabularChange is not null).Select(h => new
            {
                rowKey = h.TabularChange!.RowKey,
                columnName = h.TabularChange.ColumnName,
                oldValue = h.TabularChange.OldValue,
                newValue = h.TabularChange.NewValue,
                oldFormula = h.TabularChange.OldFormula,
                newFormula = h.TabularChange.NewFormula,
            }).ToList();
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(new { changes }, JsonWireFormat.Options));
            return doc.RootElement.Clone();
        }

        var mergedText = string.Join("\n", accepted.Select(h => h.NewText ?? h.Summary));
        using var textDoc = JsonDocument.Parse(JsonSerializer.Serialize(new { replacementText = mergedText }, JsonWireFormat.Options));
        return textDoc.RootElement.Clone();
    }

    /// <summary>
    /// Applies the accepted changes.
    /// </summary>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// <c>false</c> if an unresolved conflict stops the change; otherwise <c>true</c> after the
    /// accepted changes were applied.
    /// </returns>
    /// <seealso cref="ChangeReviewViewModel"/>
    public async Task<bool> ApplySelectedAsync(CancellationToken ct = default)
    {
        if (IsStaleConflict || HasRedactedAcceptedChange)
            return false;

        var accepted = _hunks.Where(h => h.IsAccepted).ToList();
        if (_onApplyAccepted is not null)
        {
            await _onApplyAccepted(accepted, ct).ConfigureAwait(false);
        }

        if (_controller is not null && !string.IsNullOrEmpty(RunId) && !string.IsNullOrEmpty(ToolCallId))
        {
            var decision = new ToolApprovalUserDecision(
                RunId!,
                ToolCallId!,
                IsApproved: accepted.Count > 0,
                EditedArguments: BuildFilteredEditedInput(),
                Hunks: BuildApprovalHunks());
            await _controller.DecideApprovalAsync(decision, ct).ConfigureAwait(false);
        }

        return true;
    }
}
