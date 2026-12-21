namespace Syncfusion.AI.Core;

/// <summary>
/// Whether the user is editing the target of a change review.
/// </summary>
/// <seealso cref="ChangeReviewViewModel"/>
public enum EditorLockState
{
    /// <summary>
    /// The user is not editing the target.
    /// </summary>
    /// <seealso cref="EditorLockState"/>
    Unlocked,

    /// <summary>
    /// The user is editing the target, which blocks applying the change.
    /// </summary>
    /// <seealso cref="EditorLockState"/>
    Locked,
}
