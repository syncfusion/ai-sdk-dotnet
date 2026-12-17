using System.Security.Cryptography;
using System.Text;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Append-only per-tenant SHA-256 hash-chained compliance audit sink.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Governance;
///
/// var sink = new ComplianceAuditInMemorySink();
/// var record = new ComplianceAuditRecord(
///     "audit-1", DateTimeOffset.UtcNow, "tenant-1", "user-1", "run-1", "ToolExecuted",
///     null, "refund_order", null, null, new string('a', 64), "", "");
///
/// await sink.WriteAuditRecordAsync(record);
/// Console.WriteLine(sink.GetRecords("tenant-1").Count); // 1
/// Console.WriteLine(await sink.VerifyHashChainIntegrityAsync("tenant-1")); // True
/// </code>
/// </example>
/// <seealso cref="ComplianceAuditFileSink"/>
public sealed class ComplianceAuditInMemorySink : IComplianceAuditSink
{
    /// <summary>
    /// The hash that the first record of a tenant points back to: 64 zeros.
    /// </summary>
    /// <seealso cref="ComplianceAuditInMemorySink"/>
    public static readonly string GenesisHash = new('0', 64);

    private readonly Dictionary<string, List<ComplianceAuditRecord>> _chains = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    /// <inheritdoc/>
    public Task WriteAuditRecordAsync(ComplianceAuditRecord record, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(record.TenantId))
            throw new TenantIsolationViolationException("Audit record requires a non-empty TenantId.");
        if (!ComplianceAuditEventKinds.All.Contains(record.EventType))
            throw new ArgumentException($"Unknown compliance audit event type '{record.EventType}'.", nameof(record));

        lock (_gate)
        {
            if (!_chains.TryGetValue(record.TenantId, out var chain))
            {
                chain = [];
                _chains[record.TenantId] = chain;
            }
            var previousHash = chain.Count > 0 ? chain[^1].RecordSha256 : GenesisHash;
            var recordHash = ComputeRecordHash(record, previousHash);
            chain.Add(record with { PreviousRecordSha256 = previousHash, RecordSha256 = recordHash });
        }
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<bool> VerifyHashChainIntegrityAsync(string tenantId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(tenantId))
            throw new TenantIsolationViolationException("Cannot verify hash chain for an empty TenantId.");

        lock (_gate)
        {
            if (!_chains.TryGetValue(tenantId, out var chain) || chain.Count == 0)
                return Task.FromResult(true);

            var expectedPrev = GenesisHash;
            foreach (var entry in chain)
            {
                if (!string.Equals(entry.PreviousRecordSha256, expectedPrev, StringComparison.Ordinal))
                    return Task.FromResult(false);
                var recomputed = ComputeRecordHash(entry, entry.PreviousRecordSha256);
                if (!string.Equals(entry.RecordSha256, recomputed, StringComparison.Ordinal))
                    return Task.FromResult(false);
                expectedPrev = entry.RecordSha256;
            }
            return Task.FromResult(true);
        }
    }

    /// <summary>
    /// Gets the records of a tenant.
    /// </summary>
    /// <param name="tenantId">
    /// The tenant.
    /// </param>
    /// <returns>
    /// The records, in order.
    /// </returns>
    /// <seealso cref="ComplianceAuditInMemorySink"/>
    public IReadOnlyList<ComplianceAuditRecord> GetRecords(string tenantId)
    {
        lock (_gate)
        {
            return _chains.TryGetValue(tenantId, out var chain) ? chain.ToList() : [];
        }
    }

    // Changes a record so a Governance test can check that tampering is found.
    internal void TamperRecordForTesting(string tenantId, int index, Func<ComplianceAuditRecord, ComplianceAuditRecord> mutator)
    {
        lock (_gate)
        {
            var chain = _chains[tenantId];
            chain[index] = mutator(chain[index]);
        }
    }

    /// <summary>
    /// Calculates the hash of a record, which includes the hash of the record before it.
    /// </summary>
    /// <param name="record">
    /// The record.
    /// </param>
    /// <param name="previousRecordSha256">
    /// The hash of the previous record.
    /// </param>
    /// <returns>
    /// The SHA-256 hash as lowercase hex.
    /// </returns>
    /// <seealso cref="ComplianceAuditInMemorySink"/>
    internal static string ComputeRecordHash(ComplianceAuditRecord record, string previousRecordSha256)
    {
        var withoutHash = new Dictionary<string, object?>
        {
            ["approved"] = record.IsApproved,
            ["approvalActorId"] = record.ApprovalActorId,
            ["auditId"] = record.Id,
            ["eventType"] = record.EventType,
            ["modelId"] = record.ModelId,
            ["payloadSha256"] = record.PayloadSha256,
            ["runId"] = record.RunId,
            ["tenantId"] = record.TenantId,
            ["timestampUtc"] = JsonWireFormat.FormatTimestamp(record.TimestampUtc),
            ["toolName"] = record.ToolName,
            ["userId"] = record.UserId,
        };
        var canonical = JsonCanonicalizer.Canonicalize(withoutHash);
        var bytes = Encoding.UTF8.GetBytes(canonical + previousRecordSha256);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }
}
