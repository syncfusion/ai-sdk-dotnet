namespace Syncfusion.AI.Governance;

/// <summary>
/// A stored approval.
/// </summary>
/// <param name="Id">
/// The approval.
/// </param>
/// <param name="TenantId">
/// The tenant.
/// </param>
/// <param name="UserId">
/// The user who may use it.
/// </param>
/// <param name="ConnectorId">
/// The connector it is for.
/// </param>
/// <param name="ActionId">
/// The action it is for.
/// </param>
/// <param name="Status">
/// The state.
/// </param>
/// <param name="ExpiresAtUtc">
/// When it expires, in UTC.
/// </param>
/// <param name="ArgumentsDigest">
/// The digest of the arguments that were approved.
/// </param>
/// <seealso cref="ApprovalDecisionStatus"/>
/// <seealso cref="ApprovalDecisionValidator"/>
public sealed record ApprovalDecisionRecord(
    string Id,
    string TenantId,
    string UserId,
    string ConnectorId,
    string ActionId,
    ApprovalDecisionStatus Status,
    DateTimeOffset ExpiresAtUtc,
    string ArgumentsDigest);
