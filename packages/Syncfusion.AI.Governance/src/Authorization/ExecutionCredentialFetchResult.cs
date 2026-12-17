namespace Syncfusion.AI.Governance;

/// <summary>
/// A credential that was fetched from a vault.
/// </summary>
/// <param name="AccessToken">
/// The token. Treat it as a secret.
/// </param>
/// <param name="ConnectionRevision">
/// The revision of the connection the token belongs to.
/// </param>
/// <seealso cref="ExecutionCredentialGate"/>
public sealed record ExecutionCredentialFetchResult(string AccessToken, long ConnectionRevision);
