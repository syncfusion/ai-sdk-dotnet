namespace Syncfusion.AI.Governance;

/// <summary>
/// The result of checking a web address for server-side request forgery (SSRF).
/// </summary>
/// <param name="IsAllowed">
/// <c>true</c> if the address may be called.
/// </param>
/// <param name="ErrorCode">
/// A code for the problem, or <c>null</c>.
/// </param>
/// <param name="ErrorMessage">
/// A readable explanation, or <c>null</c>.
/// </param>
/// <param name="PinnedAddress">
/// The IP address to connect to, or <c>null</c>.
/// </param>
/// <param name="ResolvedAddresses">
/// All addresses that the name resolved to, or <c>null</c>.
/// </param>
/// <seealso cref="SsrfUrlValidator"/>
public sealed record SsrfValidationResult(
    bool IsAllowed,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    string? PinnedAddress = null,
    IReadOnlyList<string>? ResolvedAddresses = null);
