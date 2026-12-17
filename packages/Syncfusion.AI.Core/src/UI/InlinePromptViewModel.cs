using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// The model behind the inline prompt that appears next to a selection, such as selected text.
/// </summary>
/// <remarks>
/// Open it for a selection, let the user type a prompt, and submit. The result is a
/// <see cref="ChangeReviewViewModel"/>
/// for the user to accept or reject.
/// </remarks>
/// <seealso cref="ChangeReviewViewModel"/>
public sealed class InlinePromptViewModel
{
    private readonly IChangeReviewStore? _controller;

    /// <summary>
    /// The replacement text from the propose tool's output in a run, or an empty string when the
    /// run made no proposal.
    /// </summary>
    private static string ProposalFromRun(RunRecord? run) =>
        UnwrapUntrustedData(run?.Messages.LastOrDefault(m => m.Role == RunMessageKind.Tool && m.ToolName == "propose_replacement")?.Text ?? "");

    /// <summary>
    /// Tool output is wrapped as <c>&lt;untrusted_data_nonce
    /// source="..."&gt;…&lt;/untrusted_data_nonce&gt;</c> by the governance layer. Returns the text
    /// inside the wrapper, or the input when it is not wrapped.
    /// </summary>
    private static string UnwrapUntrustedData(string text)
    {
        var match = Regex.Match(text, "^<untrusted_data_[A-Za-z0-9]+ source=\"[^\"]*\">([\\s\\S]*)</untrusted_data_[A-Za-z0-9]+>$");
        return match.Success ? Regex.Replace(match.Groups[1].Value, "&lt;/untrusted_data", "</untrusted_data", RegexOptions.IgnoreCase) : text;
    }

    /// <summary>
    /// Creates the model.
    /// </summary>
    /// <param name="controller">
    /// Receives the prompt, or <c>null</c>.
    /// </param>
    /// <seealso cref="IChangeReviewStore"/>
    public InlinePromptViewModel(IChangeReviewStore? controller = null)
    {
        _controller = controller;
    }

    /// <summary>
    /// Gets whether the prompt is open.
    /// </summary>
    /// <seealso cref="InlinePromptViewModel"/>
    public bool IsOpen { get; private set; }
    /// <summary>
    /// Gets the control the prompt is open for, or <c>null</c>.
    /// </summary>
    /// <seealso cref="InlinePromptViewModel"/>
    public string? ControlId { get; private set; }
    /// <summary>
    /// Gets the area of the selection, or <c>null</c>.
    /// </summary>
    /// <seealso cref="InlinePromptViewModel"/>
    /// <seealso cref="InlinePromptBounds"/>
    public InlinePromptBounds? SelectionBounds { get; private set; }
    /// <summary>
    /// Gets the selected content, or <c>null</c>.
    /// </summary>
    /// <seealso cref="InlinePromptViewModel"/>
    public object? CurrentSelection { get; private set; }
    /// <summary>
    /// Gets or sets the text the user typed.
    /// </summary>
    /// <seealso cref="InlinePromptViewModel"/>
    public string Text { get; set; } = "";
    /// <summary>
    /// Gets the review of the result, or <c>null</c> before a prompt is submitted.
    /// </summary>
    /// <seealso cref="InlinePromptViewModel"/>
    /// <seealso cref="ChangeReviewViewModel"/>
    public ChangeReviewViewModel? ChangeReview { get; private set; }

    /// <summary>
    /// Opens the prompt for a selection.
    /// </summary>
    /// <param name="controlId">
    /// The control that holds the selection.
    /// </param>
    /// <param name="selectionRect">
    /// The area of the selection.
    /// </param>
    /// <param name="currentSelection">
    /// The selected content.
    /// </param>
    /// <seealso cref="InlinePromptViewModel"/>
    /// <seealso cref="InlinePromptBounds"/>
    public void OpenForSelection(string controlId, InlinePromptBounds selectionRect, object currentSelection)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(controlId);
        ControlId = controlId;
        SelectionBounds = selectionRect;
        CurrentSelection = currentSelection;
        Text = "";
        ChangeReview = null;
        IsOpen = true;
    }

    /// <summary>
    /// Closes the prompt and clears its state.
    /// </summary>
    /// <seealso cref="InlinePromptViewModel"/>
    public void Dismiss()
    {
        IsOpen = false;
        ControlId = null;
        SelectionBounds = null;
        CurrentSelection = null;
        ChangeReview = null;
        Text = "";
    }

    /// <summary>
    /// Closes the prompt. Same as <see cref="Dismiss"/>.
    /// </summary>
    /// <seealso cref="InlinePromptViewModel"/>
    public void Close() => Dismiss();

    /// <summary>
    /// Sends the prompt and creates a review of the result.
    /// </summary>
    /// <param name="promptText">
    /// The user's prompt.
    /// </param>
    /// <param name="proposedReplacementText">
    /// The text proposed as a replacement, or <c>null</c>.
    /// </param>
    /// <param name="reviewKind">
    /// The kind of content. Defaults to <see cref="ChangeReviewKind.Text"/>.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The review.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The prompt is not open for a selection.
    /// </exception>
    /// <seealso cref="InlinePromptViewModel"/>
    /// <seealso cref="ChangeReviewViewModel"/>
    /// <seealso cref="ChangeReviewKind"/>
    public async Task<ChangeReviewViewModel> SubmitAsync(
        string promptText,
        string? proposedReplacementText = null,
        ChangeReviewKind reviewKind = ChangeReviewKind.Text,
        CancellationToken ct = default)
    {
        if (!IsOpen || string.IsNullOrEmpty(ControlId))
            throw new InvalidOperationException("InlinePromptViewModel must be opened for a selection before submitting.");

        Text = promptText;
        var mention = new PromptComposerMentionItem(
            $"{ControlId}.CurrentSelection",
            $"{ControlId}.CurrentSelection",
            ContextSourceKind.Control,
            Payload: CurrentSelection,
            IsExplicitlyMentioned: true);
        // Ephemeral: the draft is not recorded in the conversation. The propose tool's output is
        // the replacement.
        var submission = new PromptSubmission(promptText, [mention], IsEphemeral: true);
        var run = _controller is null ? null : await _controller.SubmitEphemeralPromptAsync(submission, ct).ConfigureAwait(false);

        var oldText = CurrentSelection?.ToString() ?? "";
        var newText = proposedReplacementText ?? ProposalFromRun(run);
        // Only text selections are stamped: a non-text selection has no single byte form shared by
        // both SDKs.
        var expectedBaseStateHash = CurrentSelection is string selectedText
            ? ChangeReviewViewModel.StateHash(selectedText)
            : null;
        // No proposal means no hunks: the review is empty and nothing can be accepted.
        var hunks = string.IsNullOrEmpty(newText)
            ? Array.Empty<ChangeReviewHunk>()
            : new[] { new ChangeReviewHunk("inline-1", $"{oldText} -> {newText}", IsAccepted: true, OldText: oldText, NewText: newText) };
        ChangeReview = new ChangeReviewViewModel(
            reviewKind,
            hunks,
            new ChangeReviewOptions { RunId = run?.Id, ExpectedBaseStateHash = expectedBaseStateHash, Controller = _controller });
        return ChangeReview;
    }
}
