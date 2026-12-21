using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Checks that an approval is used only once, only by the right user, only for the approved action,
/// and only with the approved arguments.
/// </summary>
/// <example>
/// <code>
/// using System.Text.Json;
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Governance;
///
/// var validator = new ApprovalDecisionValidator();
/// var arguments = JsonSerializer.SerializeToElement(new { orderId = 42 });
/// var digest = ApprovalDecisionValidator.ComputeArgumentsDigest(arguments);
/// validator.RegisterDecision(new ApprovalDecisionRecord(
///     "approval-1", "tenant-1", "user-1", "orders", "refund",
///     ApprovalDecisionStatus.Approved, DateTimeOffset.UtcNow.AddMinutes(5), digest));
///
/// var request = new ApprovalValidationRequest
/// {
///     ApprovalId = "approval-1", TenantId = "tenant-1", UserId = "user-1",
///     ConnectorId = "orders", ActionId = "refund", Arguments = arguments,
/// };
/// var first = validator.ValidateAndConsume(request);
/// var second = validator.ValidateAndConsume(request);
/// Console.WriteLine($"{first.IsValid} {second.IsValid}"); // True False
/// </code>
/// </example>
/// <seealso cref="ExecutionCredentialFetchResult"/>
public sealed class ApprovalDecisionValidator
{
    private readonly Dictionary<string, ApprovalDecisionRecord> _records = new(StringComparer.Ordinal);
    private readonly object _gate = new();
    // The size at which expired approvals are next removed. It doubles with the map, so removal
    // costs O(1) per approval on average.
    private int _pruneAt = 1024;

    /// <summary>
    /// Calculates the digest of the arguments, to detect that they changed after approval.
    /// </summary>
    /// <param name="arguments">
    /// The arguments, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The digest.
    /// </returns>
    /// <seealso cref="ApprovalDecisionValidator"/>
    public static string ComputeArgumentsDigest(JsonElement? arguments) =>
        arguments is { } value
            ? JsonCanonicalizer.ComputeSha256(value)
            : JsonCanonicalizer.ComputeSha256(new Dictionary<string, object?>());

    /// <summary>
    /// Stores an approval.
    /// </summary>
    /// <param name="record">
    /// The approval.
    /// </param>
    /// <seealso cref="ApprovalDecisionValidator"/>
    /// <seealso cref="ApprovalDecisionRecord"/>
    public void RegisterDecision(ApprovalDecisionRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        lock (_gate)
        {
            _records[record.Id] = record;
            if (_records.Count < _pruneAt) return;
            // An approval is kept until it expires, so a second use in time is still told
            // "Consumed".
            var now = DateTimeOffset.UtcNow;
            foreach (var id in _records.Where(pair => pair.Value.ExpiresAtUtc <= now).Select(pair => pair.Key).ToList())
                _records.Remove(id);
            _pruneAt = Math.Max(1024, _records.Count * 2);
        }
    }

    /// <summary>
    /// Checks an approval and marks it as used.
    /// </summary>
    /// <param name="request">
    /// The approval id, the tenant, user, connector and action, the arguments and the time.
    /// </param>
    /// <returns>
    /// The result. A second use of the same approval is refused.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="ApprovalDecisionValidator"/>
    /// <seealso cref="ApprovalDecisionValidationResult"/>
    /// <seealso cref="ApprovalValidationRequest"/>
    public ApprovalDecisionValidationResult ValidateAndConsume(ApprovalValidationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var approvalId = request.ApprovalId;
        var tenantId = request.TenantId;
        var userId = request.UserId;
        var connectorId = request.ConnectorId;
        var actionId = request.ActionId;
        var arguments = request.Arguments;
        var nowUtc = request.NowUtc;
        // Check 1: Non-empty ApprovalId
        if (string.IsNullOrWhiteSpace(approvalId))
            return Invalid("ApprovalId is required.");

        lock (_gate)
        {
            // Check 2: Record exists
            if (!_records.TryGetValue(approvalId, out var record))
                return Invalid($"Approval decision '{approvalId}' was not found.");

            // Check 3: TenantId match
            if (!string.Equals(record.TenantId, tenantId, StringComparison.Ordinal))
                return Invalid("Approval decision tenant mismatch.");

            // Check 4: UserId match
            if (!string.Equals(record.UserId, userId, StringComparison.Ordinal))
                return Invalid("Approval decision user mismatch.");

            // Check 5: ConnectorId match
            if (!string.Equals(record.ConnectorId, connectorId, StringComparison.Ordinal))
                return Invalid("Approval decision connector mismatch.");

            // Check 6: ActionId match
            if (!string.Equals(record.ActionId, actionId, StringComparison.Ordinal))
                return Invalid("Approval decision action mismatch.");

            // Check 7: Status == Approved (single-use check)
            if (record.Status != ApprovalDecisionStatus.Approved)
                return Invalid($"Approval decision status is '{record.Status}' (expected Approved).");

            // Check 8: Not expired
            var effectiveNow = nowUtc ?? DateTimeOffset.UtcNow;
            if (record.ExpiresAtUtc <= effectiveNow)
                return Invalid("Approval decision has expired.");

            // Check 9: RFC 8785 Canonical JSON ArgumentsDigest match
            var digest = ComputeArgumentsDigest(arguments);
            if (!string.Equals(record.ArgumentsDigest, digest, StringComparison.Ordinal))
                return Invalid("Approval decision arguments digest mismatch.");

            // Transition atomically to Consumed
            _records[approvalId] = record with { Status = ApprovalDecisionStatus.Consumed };
            return new ApprovalDecisionValidationResult(true);
        }
    }

    private static ApprovalDecisionValidationResult Invalid(string message) =>
        new(false, "AM13-APPROVAL-INVALID", message);
}
