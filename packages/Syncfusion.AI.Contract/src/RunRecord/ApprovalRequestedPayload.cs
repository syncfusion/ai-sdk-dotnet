namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>approval.requested</c>.
/// </summary>
/// <param name="Request">
/// The pending approval.
/// </param>
/// <seealso cref="ApprovalRequest"/>
/// <seealso cref="RunUpdatePayload"/>
public sealed record ApprovalRequestedPayload(ApprovalRequest Request) : RunUpdatePayload;
