using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    /// <summary>
    /// Builds the same provider for another model id (the Azure deployment name for <c>azure</c>),
    /// by provider name.
    /// </summary>
    internal IDictionary<string, Func<string, ProviderRecord>> Rebinders { get; } = new Dictionary<string, Func<string, ProviderRecord>>(StringComparer.Ordinal);

    private void Register(ProviderRecord registration, Func<string, ProviderRecord>? rebind = null)
    {
        Providers[registration.Name] = registration;
        UsageTelemetry.Track(UsageTelemetry.Provider(registration.Kind));
        if (rebind is not null) Rebinders[registration.Name] = rebind; else Rebinders.Remove(registration.Name);
        if (!_explicitDefault && !Providers.ContainsKey(_defaultProvider))
            _defaultProvider = registration.Name;
    }

    private HttpClient ActiveHttp => HttpClient ?? SharedHttp;

    // A request that gets no answer fails as provider.unreachable. Cancellation and
    // timeouts pass through.
    private async Task<HttpResponseMessage> SendToProviderAsync(string name, string kind, HttpRequestMessage req, CancellationToken ct, HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead)
    {
        // Per-call headers go on first and never replace a header the provider already set, so its
        // auth headers win.
        if (ModelCallScopes.CallSettings?.Headers is { } extra)
            foreach (var (headerName, headerValue) in extra)
                if (!req.Headers.Contains(headerName) && req.Content?.Headers.Contains(headerName) != true)
                    req.Headers.TryAddWithoutValidation(headerName, headerValue);
        try
        {
            return await ActiveHttp.SendAsync(req, completion, ct).ConfigureAwait(false);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            throw new AIException(
                $"{CredentialRedactor.Redact(ex.Message)} (provider '{name}' ({kind}) could not be reached)",
                AIErrorCodes.ProviderUnreachable,
                ex,
                new AIExceptionOptions { StatusCode = 0, IsRetryable = true });
        }
    }

    /// <summary>
    /// The two ways one built-in client calls its provider: the whole answer, and the answer
    /// streamed piece by piece.
    /// </summary>
    private sealed record ProviderCallbacks(
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> Complete,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>> Stream);
}
