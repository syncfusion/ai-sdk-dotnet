using System.Text.Json;

namespace Syncfusion.AI.Governance;

/// <summary>
/// The call to check against a stored approval, for
/// <see cref="ApprovalDecisionValidator.ValidateAndConsume"/>.
/// </summary>
/// <example>
/// <code>
/// var request = new ApprovalValidationRequest
/// {
///     ApprovalId = "approval-1", TenantId = "tenant-1", UserId = "user-1",
///     ConnectorId = "orders", ActionId = "refund",
/// };
/// </code>
/// </example>
/// <seealso cref="ApprovalDecisionValidator"/>
public sealed class ApprovalValidationRequest
{
    /// <summary>
    /// The approval, or <c>null</c>. A missing approval is refused.
    /// </summary>
    /// <seealso cref="ApprovalValidationRequest"/>
    public string? ApprovalId { get; init; }

    /// <summary>
    /// The tenant.
    /// </summary>
    /// <seealso cref="ApprovalValidationRequest"/>
    public required string TenantId { get; init; }

    /// <summary>
    /// The user.
    /// </summary>
    /// <seealso cref="ApprovalValidationRequest"/>
    public required string UserId { get; init; }

    /// <summary>
    /// The connector.
    /// </summary>
    /// <seealso cref="ApprovalValidationRequest"/>
    public required string ConnectorId { get; init; }

    /// <summary>
    /// The action.
    /// </summary>
    /// <seealso cref="ApprovalValidationRequest"/>
    public required string ActionId { get; init; }

    /// <summary>
    /// The arguments of the call, or <c>null</c> for none. They are compared with the digest of the
    /// approved arguments.
    /// </summary>
    /// <seealso cref="ApprovalValidationRequest"/>
    public JsonElement? Arguments { get; init; }

    /// <summary>
    /// The current time, or <c>null</c> for the system clock.
    /// </summary>
    /// <seealso cref="ApprovalValidationRequest"/>
    public DateTimeOffset? NowUtc { get; init; }
}
