namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Everything the user sent from the prompt box.
    /// </summary>
    /// <param name="Text">
    /// The prompt text.
    /// </param>
    /// <param name="Mentions">
    /// Items the user mentioned, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="SlashCommand">
    /// A slash command, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Attachments">
    /// Attached files, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="SelectedModelOrPolicy">
    /// The model or policy the user picked, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="PromptComposerMentionItem"/>
    /// <seealso cref="PromptAttachment"/>
    /// <param name="IsEphemeral">
    /// <c>true</c> for a prompt that is not recorded in the conversation, such as an inline editor
    /// draft. Defaults to <c>false</c>.
    /// </param>
    public sealed record PromptSubmission(
        string Text,
        IReadOnlyList<PromptComposerMentionItem>? Mentions = null,
        PromptComposerSlashCommand? SlashCommand = null,
        IReadOnlyList<PromptAttachment>? Attachments = null,
        string? SelectedModelOrPolicy = null,
        bool IsEphemeral = false);
}
