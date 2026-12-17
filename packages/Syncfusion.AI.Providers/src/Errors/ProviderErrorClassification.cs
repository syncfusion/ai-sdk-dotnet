namespace Syncfusion.AI.Providers;

/// <summary>
/// How a provider failure was classified.
/// </summary>
/// <param name="Reason">
/// The reason.
/// </param>
/// <param name="ShouldTripCircuitBreaker">
/// <c>true</c> if repeated failures like this one should take the provider out of rotation.
/// </param>
/// <param name="RetryAfter">
/// How long the provider asked to wait, or <c>null</c>.
/// </param>
internal sealed record ProviderErrorClassification(
    ProviderErrorKind Reason,
    bool ShouldTripCircuitBreaker,
    int? RetryAfter = null);
