using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Where a context item comes from.
    /// </summary>
    /// <seealso cref="ContextAuditEntry"/>
    /// <seealso cref="PromptComposerMentionItem"/>
    public enum ContextSourceKind
    {
        /// <summary>
        /// State of a UI control.
        /// </summary>
        /// <seealso cref="ContextSourceKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        /// <seealso cref="PromptComposerMentionItem"/>
        [JsonStringEnumMemberName("Control")] Control,
        /// <summary>
        /// Content of a document.
        /// </summary>
        /// <seealso cref="ContextSourceKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        /// <seealso cref="PromptComposerMentionItem"/>
        [JsonStringEnumMemberName("Document")] Document,
        /// <summary>
        /// Information about the current user or tenant.
        /// </summary>
        /// <seealso cref="ContextSourceKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        /// <seealso cref="PromptComposerMentionItem"/>
        [JsonStringEnumMemberName("UserTenant")] UserTenant,
        /// <summary>
        /// The result of a tool call.
        /// </summary>
        /// <seealso cref="ContextSourceKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        /// <seealso cref="PromptComposerMentionItem"/>
        [JsonStringEnumMemberName("Tool")] Tool,
        /// <summary>
        /// Earlier messages in the conversation.
        /// </summary>
        /// <seealso cref="ContextSourceKind"/>
        /// <seealso cref="ContextAuditEntry"/>
        /// <seealso cref="PromptComposerMentionItem"/>
        [JsonStringEnumMemberName("Conversation")] Conversation,
    }
}
