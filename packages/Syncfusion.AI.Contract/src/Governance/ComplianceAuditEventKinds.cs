namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The names of events written to the compliance audit log.
    /// </summary>
    /// <seealso cref="ComplianceAuditRecord"/>
    public static class ComplianceAuditEventKinds
    {
        /// <summary>
        /// A user prompt was received.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string PromptSubmitted = "PromptSubmitted";
        /// <summary>
        /// Context was masked before it was sent to a model.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string ContextMasked = "ContextMasked";
        /// <summary>
        /// A guardrail found a problem.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string GuardrailTriggered = "GuardrailTriggered";
        /// <summary>
        /// A tool call was allowed.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string ToolAuthorized = "ToolAuthorized";
        /// <summary>
        /// A tool call was denied.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string ToolAuthorizationDenied = "ToolAuthorizationDenied";
        /// <summary>
        /// A tool call was sent for approval.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string ApprovalRequested = "ApprovalRequested";
        /// <summary>
        /// An approval request was decided.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string ApprovalDecided = "ApprovalDecided";
        /// <summary>
        /// A tool ran.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string ToolExecuted = "ToolExecuted";
        /// <summary>
        /// A UI control was changed.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string ControlMutated = "ControlMutated";
        /// <summary>
        /// A document was changed.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string DocumentModified = "DocumentModified";
        /// <summary>
        /// Content was removed from a document.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string DocumentRedacted = "DocumentRedacted";
        /// <summary>
        /// Stored memory was deleted.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public const string MemoryForgotten = "MemoryForgotten";

        /// <summary>
        /// The set of all audit event names.
        /// </summary>
        /// <seealso cref="ComplianceAuditEventKinds"/>
        public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
        {
            PromptSubmitted, ContextMasked, GuardrailTriggered, ToolAuthorized, ToolAuthorizationDenied,
            ApprovalRequested, ApprovalDecided, ToolExecuted, ControlMutated, DocumentModified,
            DocumentRedacted, MemoryForgotten,
        };
    }
}
