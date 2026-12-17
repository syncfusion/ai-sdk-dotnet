namespace Syncfusion.AI.Core;

/// <summary>
/// The run, the state hashes, the three states of a conflict and the callbacks of a
/// <see cref="ChangeReviewViewModel"/>.
/// </summary>
/// <example>
/// <code>
/// var review = ChangeReviewViewModel.FromUnifiedPatch(patchText,
///     new ChangeReviewOptions { RunId = run.Id, ToolCallId = "call-1" });
/// </code>
/// </example>
/// <seealso cref="ChangeReviewViewModel"/>
public sealed class ChangeReviewOptions
{
    /// <summary>
    /// The run, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    public string? RunId { get; init; }

    /// <summary>
    /// The tool call that proposed the change, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    public string? ToolCallId { get; init; }

    /// <summary>
    /// The tool, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    public string? ToolName { get; init; }

    /// <summary>
    /// The state hash the change is based on, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    public string? ExpectedBaseStateHash { get; init; }

    /// <summary>
    /// The state hash now, or <c>null</c> to use the expected hash.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    public string? CurrentStateHash { get; init; }

    /// <summary>
    /// Whether the user is editing. Defaults to <see cref="EditorLockState.Unlocked"/>.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    /// <seealso cref="EditorLockState"/>
    public EditorLockState EditorLock { get; init; }

    /// <summary>
    /// The state the agent started from, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    public object? BaseState { get; init; }

    /// <summary>
    /// The state the user has now, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    public object? CurrentUserState { get; init; }

    /// <summary>
    /// The state the agent proposes, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    public object? ProposedAgentState { get; init; }

    /// <summary>
    /// Applies the accepted changes, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    public Func<IReadOnlyList<ChangeReviewHunk>, CancellationToken, Task>? OnApplyAccepted { get; init; }

    /// <summary>
    /// Applies the accepted cell changes of <see cref="ChangeReviewViewModel.FromTabularChanges"/>,
    /// or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    public Func<IReadOnlyList<ChangeReviewCellChange>, CancellationToken, Task>? OnApplyTabular { get; init; }

    /// <summary>
    /// Receives the decision, or <c>null</c>.
    /// </summary>
    /// <seealso cref="ChangeReviewOptions"/>
    /// <seealso cref="IChangeReviewStore"/>
    public IChangeReviewStore? Controller { get; init; }
}
