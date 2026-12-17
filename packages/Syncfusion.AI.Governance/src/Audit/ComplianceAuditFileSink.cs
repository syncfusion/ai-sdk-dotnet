using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Durable file-backed per-tenant SHA-256 hash-chained compliance audit sink.
/// </summary>
/// <remarks>
/// A file is named <c>audit-&lt;sha256 of the tenant id&gt;.jsonl</c>. One process must own the
/// folder.
/// </remarks>
/// <seealso cref="TenantIsolationMode"/>
public sealed class ComplianceAuditFileSink : IComplianceAuditSink
{
    private readonly string _directory;
    private readonly object _gate = new();
    // The last hash of each tenant's chain, and whether its file ends inside a line (a write that a
    // crash cut short).
    private readonly Dictionary<string, (string RecordSha256, bool EndsMidLine)> _tails = new(StringComparer.Ordinal);

    /// <summary>
    /// Creates the sink.
    /// </summary>
    /// <param name="directory">
    /// The folder where the audit files are written.
    /// </param>
    /// <seealso cref="TenantIsolationMode"/>
    public ComplianceAuditFileSink(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
        Directory.CreateDirectory(_directory);
    }

    /// <inheritdoc/>
    public Task WriteAuditRecordAsync(ComplianceAuditRecord record, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(record.TenantId))
            throw new TenantIsolationViolationException("Audit record requires a non-empty TenantId.");
        if (!ComplianceAuditEventKinds.All.Contains(record.EventType))
            throw new ArgumentException($"Unknown compliance audit event type '{record.EventType}'.", nameof(record));

        lock (_gate)
        {
            // shortcut: the tail is cached in this instance, so one process (one sink) must own the
            // folder; use a database-backed sink for several writers.
            if (!_tails.TryGetValue(record.TenantId, out var tail))
            {
                var text = ReadTextNoLock(record.TenantId);
                var chain = ParseChain(text);
                tail = (chain.Count > 0 ? chain[^1].RecordSha256! : ComplianceAuditInMemorySink.GenesisHash, text.Length > 0 && !text.EndsWith('\n'));
            }
            var previousHash = tail.RecordSha256;
            var recordHash = ComplianceAuditInMemorySink.ComputeRecordHash(record, previousHash);
            var finalized = record with { PreviousRecordSha256 = previousHash, RecordSha256 = recordHash };
            File.AppendAllText(GetTenantPath(record.TenantId), (tail.EndsMidLine ? "\n" : "") + JsonSerializer.Serialize(finalized, JsonWireFormat.Options) + "\n", Encoding.UTF8);
            _tails[record.TenantId] = (recordHash, false);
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
            var chain = ReadChainNoLock(tenantId);
            if (chain.Count == 0) return Task.FromResult(true);
            var expectedPrev = ComplianceAuditInMemorySink.GenesisHash;
            foreach (var entry in chain)
            {
                if (!string.Equals(entry.PreviousRecordSha256, expectedPrev, StringComparison.Ordinal))
                    return Task.FromResult(false);
                var recomputed = ComplianceAuditInMemorySink.ComputeRecordHash(entry, entry.PreviousRecordSha256);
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
    /// <seealso cref="ComplianceAuditFileSink"/>
    public IReadOnlyList<ComplianceAuditRecord> GetRecords(string tenantId)
    {
        lock (_gate)
        {
            return ReadChainNoLock(tenantId);
        }
    }

    // The file name is a hash of the tenant id, so two tenants never share a file: replacing
    // characters made
    // "acme eu" and "acme_eu" one file, and "Acme" and "acme" one file on a case-insensitive disk.
    private string GetTenantPath(string tenantId) =>
        Path.Combine(_directory, $"audit-{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(tenantId))).ToLowerInvariant()}.jsonl");

    private string ReadTextNoLock(string tenantId)
    {
        var path = GetTenantPath(tenantId);
        return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : "";
    }

    // A line that does not parse is a write cut short by a crash; it never joined the chain, so it
    // is skipped.
    // A record removed or changed on purpose still breaks the chain, because the next record names
    // its hash.
    private static List<ComplianceAuditRecord> ParseChain(string text)
    {
        var chain = new List<ComplianceAuditRecord>();
        foreach (var line in text.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            try
            {
                if (JsonSerializer.Deserialize<ComplianceAuditRecord>(line.TrimEnd('\r'), JsonWireFormat.Options) is { } entry) chain.Add(entry);
            }
            catch (JsonException)
            {
                // skipped: see above
            }
        }
        return chain;
    }

    private List<ComplianceAuditRecord> ReadChainNoLock(string tenantId) => ParseChain(ReadTextNoLock(tenantId));
}
