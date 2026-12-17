namespace Syncfusion.AI.Governance;

/// <summary>
/// The result of checking an approval.
/// </summary>
/// <param name="IsValid">
/// <c>true</c> if the approval may be used.
/// </param>
/// <param name="ErrorCode">
/// A code for the problem, or <c>null</c>.
/// </param>
/// <param name="ErrorMessage">
/// A readable explanation, or <c>null</c>.
/// </param>
/// <seealso cref="ApprovalDecisionValidator"/>
public sealed record ApprovalDecisionValidationResult(
    bool IsValid,
    string? ErrorCode = null,
    string? ErrorMessage = null);
