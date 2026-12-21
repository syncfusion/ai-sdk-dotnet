using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// A report of what went into a prompt's context and what was left out.
    /// </summary>
    /// <param name="TokenBudget">
    /// Maximum tokens allowed for context.
    /// </param>
    /// <param name="TotalTokensUsed">
    /// Tokens actually used.
    /// </param>
    /// <param name="RequiresLocalModel">
    /// <c>true</c> when an item forces the use of a local model.
    /// </param>
    /// <param name="Fingerprint">
    /// Hash of the context that was sent.
    /// </param>
    /// <param name="IncludedItems">
    /// Items placed in the prompt.
    /// </param>
    /// <param name="TrimmedItems">
    /// Items dropped.
    /// </param>
    /// <param name="MaskedItems">
    /// Items sent with masked fields.
    /// </param>
    /// <seealso cref="ContextAuditEntry"/>
    public sealed record ContextReport(
        int TokenBudget,
        int TotalTokensUsed,
[property: System.Text.Json.Serialization.JsonPropertyName("requiresLocalModel")] bool RequiresLocalModel,
[property: System.Text.Json.Serialization.JsonPropertyName("contextFingerprint")] string Fingerprint,
        [property: JsonConverter(typeof(JsonValueListConverter<ContextAuditEntry>))][property: System.Text.Json.Serialization.JsonPropertyName("included")] IReadOnlyList<ContextAuditEntry> IncludedItems,
        [property: JsonConverter(typeof(JsonValueListConverter<ContextAuditEntry>))][property: System.Text.Json.Serialization.JsonPropertyName("trimmed")] IReadOnlyList<ContextAuditEntry> TrimmedItems,
        [property: JsonConverter(typeof(JsonValueListConverter<ContextAuditEntry>))][property: System.Text.Json.Serialization.JsonPropertyName("masked")] IReadOnlyList<ContextAuditEntry> MaskedItems);
}
