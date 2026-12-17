namespace Syncfusion.AI.Contract;

/// <summary>
/// The payload of <c>approval.decided</c>.
/// </summary>
/// <param name="Decision">
/// The decision.
/// </param>
/// <seealso cref="ApprovalEvent"/>
/// <seealso cref="RunUpdatePayload"/>
public sealed record ApprovalDecidedPayload(ApprovalEvent Decision) : RunUpdatePayload;
