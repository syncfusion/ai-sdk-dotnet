namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Stores audit records and checks that the hash chain is intact.
    /// </summary>
    /// <seealso cref="ComplianceAuditRecord"/>
    public interface IComplianceAuditSink
    {
        /// <summary>
        /// Appends a record to the audit log.
        /// </summary>
        /// <param name="record">
        /// The record to write.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <seealso cref="IComplianceAuditSink"/>
        /// <seealso cref="ComplianceAuditRecord"/>
        Task WriteAuditRecordAsync(ComplianceAuditRecord record, CancellationToken ct = default);
        /// <summary>
        /// Checks that no record of a tenant has been changed or removed.
        /// </summary>
        /// <param name="tenantId">
        /// The tenant to check.
        /// </param>
        /// <param name="ct">
        /// Cancels the operation.
        /// </param>
        /// <returns>
        /// <c>true</c> if every record links to the one before it.
        /// </returns>
        /// <seealso cref="IComplianceAuditSink"/>
        Task<bool> VerifyHashChainIntegrityAsync(string tenantId, CancellationToken ct = default);
    }
}
