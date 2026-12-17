namespace Syncfusion.AI.Providers;

/// <summary>
/// Retry rules for provider failures.
/// </summary>
internal static class ProviderErrors
{
    /// <summary>
    /// Whether a failure of this kind is worth retrying: rate limits, server errors and timeouts.
    /// </summary>
    /// <param name="kind">
    /// How the call failed.
    /// </param>
    /// <returns>
    /// <c>true</c> for <see cref="ProviderErrorKind.RateLimited"/>,
    /// <see cref="ProviderErrorKind.UpstreamServerError"/> and
    /// <see cref="ProviderErrorKind.Timeout"/>.
    /// </returns>
    internal static bool IsRetryable(ProviderErrorKind kind) =>
        kind is ProviderErrorKind.RateLimited or ProviderErrorKind.UpstreamServerError or ProviderErrorKind.Timeout;
}
