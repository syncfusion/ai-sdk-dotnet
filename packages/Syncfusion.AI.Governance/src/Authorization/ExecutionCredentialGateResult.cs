namespace Syncfusion.AI.Governance;

/// <summary>
/// The result of getting a credential.
/// </summary>
/// <param name="IsSuccessful">
/// <c>true</c> if a credential was obtained.
/// </param>
/// <param name="AccessToken">
/// The token, or <c>null</c>. Treat it as a secret.
/// </param>
/// <param name="ErrorCode">
/// A code for the problem, or <c>null</c>.
/// </param>
/// <param name="ErrorMessage">
/// A readable explanation, or <c>null</c>.
/// </param>
/// <seealso cref="ExecutionCredentialGate"/>
public sealed record ExecutionCredentialGateResult(
    bool IsSuccessful,
    string? AccessToken = null,
    string? ErrorCode = null,
    string? ErrorMessage = null);
