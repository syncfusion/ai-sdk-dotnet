namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// An item the user mentioned in the prompt box, such as a file or record.
    /// </summary>
    /// <param name="Id">
    /// Item identifier.
    /// </param>
    /// <param name="Label">
    /// Display label.
    /// </param>
    /// <param name="SourceKind">
    /// Where the item comes from.
    /// </param>
    /// <param name="Payload">
    /// The item data, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="PayloadResolver">
    /// Loads the item data on demand, or <c>null</c>.
    /// </param>
    /// <param name="IsExplicitlyMentioned">
    /// <c>true</c> when the user typed the mention. Defaults to <c>true</c>.
    /// </param>
    /// <seealso cref="PromptSubmission"/>
    public sealed record PromptComposerMentionItem(
        string Id,
        string Label,
        ContextSourceKind SourceKind,
        object? Payload = null,
        Func<CancellationToken, Task<object?>>? PayloadResolver = null,
        bool IsExplicitlyMentioned = true);
}
