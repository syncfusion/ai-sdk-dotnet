using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Why a context item was included, trimmed or masked.
    /// </summary>
    /// <seealso cref="ContextAuditEntry"/>
    public enum ContextAuditReasonKind
    {
        /// <summary>
        /// The user pinned or mentioned the item.
        /// </summary>
        /// <seealso cref="ContextAuditReasonKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        [JsonStringEnumMemberName("PinnedMention")] PinnedMention,
        /// <summary>
        /// The item belongs to the control that has focus.
        /// </summary>
        /// <seealso cref="ContextAuditReasonKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        [JsonStringEnumMemberName("FocusedControl")] FocusedControl,
        /// <summary>
        /// The item ranked high enough to fit in the budget.
        /// </summary>
        /// <seealso cref="ContextAuditReasonKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        [JsonStringEnumMemberName("RankedFit")] RankedFit,
        /// <summary>
        /// Older history was summarized to save tokens.
        /// </summary>
        /// <seealso cref="ContextAuditReasonKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        [JsonStringEnumMemberName("CompactedHistory")] CompactedHistory,
        /// <summary>
        /// The item was dropped because it was not relevant enough.
        /// </summary>
        /// <seealso cref="ContextAuditReasonKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        [JsonStringEnumMemberName("LowRelevance")] LowRelevance,
        /// <summary>
        /// The item was dropped because the token budget was full.
        /// </summary>
        /// <seealso cref="ContextAuditReasonKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        [JsonStringEnumMemberName("BudgetExceeded")] BudgetExceeded,
        /// <summary>
        /// Personal data in the item was masked.
        /// </summary>
        /// <seealso cref="ContextAuditReasonKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        [JsonStringEnumMemberName("MaskedPii")] MaskedPii,
        /// <summary>
        /// A policy excluded the item.
        /// </summary>
        /// <seealso cref="ContextAuditReasonKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        [JsonStringEnumMemberName("ExcludedByPolicy")] ExcludedByPolicy,
        /// <summary>
        /// The item can only be used with a local model.
        /// </summary>
        /// <seealso cref="ContextAuditReasonKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        [JsonStringEnumMemberName("ConfidentialLocalOnly")] ConfidentialLocalOnly,
        /// <summary>
        /// The item's provider did not return in time.
        /// </summary>
        /// <seealso cref="ContextAuditReasonKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        [JsonStringEnumMemberName("ProviderTimeout")] ProviderTimeout,
    }
}
