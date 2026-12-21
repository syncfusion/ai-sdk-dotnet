namespace Syncfusion.AI.Governance;

/// <summary>
/// Hands out a credential only after the call was authorized, and checks again after the credential
/// is fetched.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Governance;
///
/// var gate = new ExecutionCredentialGate();
///
/// var granted = await gate.AcquireCredentialAsync(
///     _ =&gt; Task.FromResult(true),
///     _ =&gt; Task.FromResult(new ExecutionCredentialFetchResult("vault-token", 1)),
///     (revision, _) =&gt; Task.FromResult(revision == 1));
/// Console.WriteLine($"{granted.IsSuccessful} {granted.AccessToken}"); // True vault-token
///
/// var denied = await gate.AcquireCredentialAsync(
///     _ =&gt; Task.FromResult(false),
///     _ =&gt; throw new InvalidOperationException("The vault is not contacted."),
///     (_, _) =&gt; Task.FromResult(true));
/// Console.WriteLine($"{denied.IsSuccessful} {denied.ErrorCode}"); // False POLICY_DENIED_PRE_FETCH
/// </code>
/// </example>
/// <seealso cref="GuardrailOnnxNerClassifier"/>
public sealed class ExecutionCredentialGate
{
    /// <summary>
    /// Gets a credential in three steps: check the call, fetch the credential, and check again that
    /// nothing changed.
    /// </summary>
    /// <param name="preAuthorizeAsync">
    /// Checks that the call is allowed before the credential is fetched.
    /// </param>
    /// <param name="fetchCredentialAsync">
    /// Fetches the credential.
    /// </param>
    /// <param name="verifyPostFetchAndRevisionAsync">
    /// Checks after the fetch that the call is still allowed and the connection did not change. It
    /// receives the revision.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The result. No credential is returned if a check fails.
    /// </returns>
    /// <seealso cref="ExecutionCredentialGate"/>
    /// <seealso cref="ExecutionCredentialGateResult"/>
    /// <seealso cref="ExecutionCredentialFetchResult"/>
    public async Task<ExecutionCredentialGateResult> AcquireCredentialAsync(
        Func<CancellationToken, Task<bool>> preAuthorizeAsync,
        Func<CancellationToken, Task<ExecutionCredentialFetchResult>> fetchCredentialAsync,
        Func<long, CancellationToken, Task<bool>> verifyPostFetchAndRevisionAsync,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(preAuthorizeAsync);
        ArgumentNullException.ThrowIfNull(fetchCredentialAsync);
        ArgumentNullException.ThrowIfNull(verifyPostFetchAndRevisionAsync);

        // Phase 1: Pre-authorization BEFORE touching credential store
        if (!await preAuthorizeAsync(ct).ConfigureAwait(false))
        {
            return new ExecutionCredentialGateResult(false, ErrorCode: "POLICY_DENIED_PRE_FETCH", ErrorMessage: "Authorization failed before credential fetch; vault was not contacted.");
        }

        var fetched = await fetchCredentialAsync(ct).ConfigureAwait(false);

        // Phase 2: Re-verify authorization and ConnectionRevision to close TOCTOU window
        if (!await verifyPostFetchAndRevisionAsync(fetched.ConnectionRevision, ct).ConfigureAwait(false))
        {
            return new ExecutionCredentialGateResult(false, ErrorCode: "TOCTOU_REVISION_STALE", ErrorMessage: "Connection revision or authorization changed during credential acquisition.");
        }

        return new ExecutionCredentialGateResult(true, AccessToken: fetched.AccessToken);
    }
}
