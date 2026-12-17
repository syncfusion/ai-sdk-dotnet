using System.Text.RegularExpressions;

namespace Syncfusion.AI.Core;

// A copy of the HTTP error classification the runner needs. Syncfusion.AI.Providers owns the
// original (ProviderWireNormalizer); Core takes no Providers dependency.
internal enum HttpErrorReason { Timeout, AuthFailed, ModelNotFound, RateLimited, Upstream5xx, ContextLengthExceeded, ContentFilterBlocked, InvalidRequest }

internal sealed record HttpErrorClassification(HttpErrorReason Reason, bool ShouldTripCircuitBreaker, int? RetryAfterSeconds = null);
