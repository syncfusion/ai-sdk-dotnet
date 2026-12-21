namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// One entry in the tamper-evident audit log.
    /// </summary>
    /// <remarks>
    /// Each record stores the hash of the record before it, so changing or deleting an old record
    /// breaks the chain.
    /// </remarks>
    /// <param name="Id">
    /// Unique identifier of the record.
    /// </param>
    /// <param name="TimestampUtc">
    /// When the event happened, in UTC.
    /// </param>
    /// <param name="TenantId">
    /// Tenant identifier.
    /// </param>
    /// <param name="UserId">
    /// User identifier.
    /// </param>
    /// <param name="RunId">
    /// The run the event belongs to.
    /// </param>
    /// <param name="EventType">
    /// One of the names in <see cref="ComplianceAuditEventKinds"/>.
    /// </param>
    /// <param name="ModelId">
    /// Model involved, or <c>null</c>.
    /// </param>
    /// <param name="ToolName">
    /// Tool involved, or <c>null</c>.
    /// </param>
    /// <param name="ApprovalActorId">
    /// User who decided an approval, or <c>null</c>.
    /// </param>
    /// <param name="IsApproved">
    /// The approval decision, or <c>null</c> when not applicable.
    /// </param>
    /// <param name="PayloadSha256">
    /// SHA-256 hash of the event data. The data itself is not stored.
    /// </param>
    /// <param name="PreviousRecordSha256">
    /// Hash of the previous record in the chain.
    /// </param>
    /// <param name="RecordSha256">
    /// Hash of this record.
    /// </param>
    /// <seealso cref="IComplianceAuditSink"/>
    public sealed record ComplianceAuditRecord(
        string Id,
        DateTimeOffset TimestampUtc,
        string TenantId,
        string UserId,
        string RunId,
        string EventType,
        string? ModelId,
        string? ToolName,
        string? ApprovalActorId,
        bool? IsApproved,
        string PayloadSha256,
        string PreviousRecordSha256,
        string RecordSha256);
}
