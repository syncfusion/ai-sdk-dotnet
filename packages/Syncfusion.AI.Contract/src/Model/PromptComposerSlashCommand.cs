namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A slash command the user typed in the prompt box.
    /// </summary>
    /// <param name="Name">
    /// The command name.
    /// </param>
    /// <param name="Description">
    /// What the command does.
    /// </param>
    /// <param name="ArgumentHint">
    /// Hint shown for the arguments, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="RawArguments">
    /// The text typed after the command, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="PromptSubmission"/>
    public sealed record PromptComposerSlashCommand(
        string Name,
        string Description,
        string? ArgumentHint = null,
        string? RawArguments = null);
}
