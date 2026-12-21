namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Audit entry for one context item considered for a prompt.
    /// </summary>
    /// <param name="ItemId">
    /// The item identifier.
    /// </param>
    /// <param name="SourceKind">
    /// Where the item comes from.
    /// </param>
    /// <param name="Name">
    /// Display name.
    /// </param>
    /// <param name="TokenCount">
    /// Estimated tokens the item uses.
    /// </param>
    /// <param name="Reason">
    /// Why the item was included, trimmed or masked.
    /// </param>
    /// <param name="Score">
    /// Relevance score, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="MaskedFields">
    /// Fields that were masked, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="ContextReport"/>
    public sealed record ContextAuditEntry(
        string ItemId,
        ContextSourceKind SourceKind,
        string Name,
        int TokenCount,
        ContextAuditReasonKind Reason,
        double? Score = null,
        IReadOnlyList<string>? MaskedFields = null);
}
