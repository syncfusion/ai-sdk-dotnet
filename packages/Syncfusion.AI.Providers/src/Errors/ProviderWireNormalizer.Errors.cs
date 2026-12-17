using System.Globalization;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

/// <summary>
/// The error-reading members of <see cref="ProviderWireNormalizer"/>.
/// </summary>
/// <seealso cref="ModelCapabilities"/>
public static partial class ProviderWireNormalizer
{
    // A provider can send any number; a day is longer than any wait the SDK honors, and it keeps
    // the value inside int.
    private const double MaxRetryAfterSeconds = 86400;

    // A whole number of seconds, rounded up, or null. The header is seconds ("120") or an HTTP
    // date; without one, the body is
    // searched for "try again in 1.2s" / "850ms" or "retry-after: 30". Taking the first small
    // number instead read "gpt-4" as 4
    // seconds and a date's day of the month as the wait.
    private static readonly Regex RetrySecondsRegex = new(@"^\d+(\.\d+)?$", RegexOptions.CultureInvariant);
    private static readonly Regex RetryHintRegex = new(@"(?:try again in|retry[-\s]?after[:\s])\s*(\d+(?:\.\d+)?)\s*(milliseconds?|ms|seconds?|secs?|s|minutes?|mins?|hours?|hrs?|h)?(?![A-Za-z])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// Adds every string value in the current call's <c>ProviderOptions</c> to
    /// <paramref name="credentials"/>. Providers often echo a
    /// rejected parameter, and option values are host data that must not reach the run record.
    /// Values under 8 characters are not stripped.
    /// </summary>
    internal static IEnumerable<string?> WithOptionValues(IEnumerable<string?>? credentials)
    {
        var found = new List<string?>(credentials ?? []);
        void Walk(System.Text.Json.Nodes.JsonNode? node)
        {
            switch (node)
            {
                case System.Text.Json.Nodes.JsonValue v when v.TryGetValue<string>(out var text): found.Add(text); break;
                case System.Text.Json.Nodes.JsonArray a: foreach (var item in a) Walk(item); break;
                case System.Text.Json.Nodes.JsonObject o: foreach (var pair in o) Walk(pair.Value); break;
            }
        }
        foreach (var fragment in ModelCallScopes.CallSettings?.ProviderOptions?.Values ?? []) Walk(fragment);
        return found;
    }

    /// <summary>
    /// Builds the exception for a provider's failed HTTP answer: <c>&lt;label&gt; HTTP
    /// &lt;status&gt;: &lt;body&gt;</c>, with the
    /// credentials and any key-shaped text removed from the body. Every status gives an
    /// <c>AIException</c> with a code,
    /// <c>AIException.StatusCode</c>, <c>AIException.IsRetryable</c> and, for a 429,
    /// <c>AIException.RetryAfterSeconds</c>.
    /// Custom clients and test doubles can use it to fail the way the built-in providers do.
    /// </summary>
    /// <param name="label">
    /// Who failed, such as <c>OpenAI provider 'main'</c>.
    /// </param>
    /// <param name="statusCode">
    /// The HTTP status.
    /// </param>
    /// <param name="responseBody">
    /// The response body.
    /// </param>
    /// <param name="credentials">
    /// Values to remove from the body, such as the API key that was sent.
    /// </param>
    /// <param name="retryAfter">
    /// The <c>Retry-After</c> response header, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The exception to throw.
    /// </returns>
    /// <example>
    /// <code>
    /// throw ProviderWireNormalizer.CreateHttpException("OpenAI provider 'main'", 401, body,
    ///     [apiKey]);
    /// </code>
    /// </example>
    /// <seealso cref="ProviderWireNormalizer"/>
    public static AIException CreateHttpException(string label, int statusCode, string responseBody, IEnumerable<string?>? credentials = null, System.Net.Http.Headers.RetryConditionHeaderValue? retryAfter = null) =>
        CreateHttpException(label, statusCode, responseBody, credentials, RetryAfterText(retryAfter));

    /// <summary>
    /// The same as the overload that takes a header object, for a <c>Retry-After</c> value already
    /// read as text (seconds or an HTTP date).
    /// </summary>
    /// <param name="label">
    /// Who failed, such as <c>OpenAI provider 'main'</c>.
    /// </param>
    /// <param name="statusCode">
    /// The HTTP status.
    /// </param>
    /// <param name="responseBody">
    /// The response body.
    /// </param>
    /// <param name="credentials">
    /// Values to remove from the body.
    /// </param>
    /// <param name="retryAfterHeader">
    /// The <c>Retry-After</c> value as text, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The exception to throw.
    /// </returns>
    /// <seealso cref="ProviderWireNormalizer"/>
    public static AIException CreateHttpException(string label, int statusCode, string responseBody, IEnumerable<string?>? credentials, string? retryAfterHeader)
    {
        var message = $"{label} HTTP {statusCode}: {CredentialRedactor.Redact(responseBody, WithOptionValues(credentials))}";
        var classified = ClassifyHttpError(statusCode, responseBody, retryAfterHeader);
        var code = classified.Reason switch
        {
            ProviderErrorKind.Timeout => AIErrorCodes.ProviderUnreachable,
            ProviderErrorKind.AuthFailed => AIErrorCodes.ProviderAuthRejected,
            ProviderErrorKind.ModelNotFound => AIErrorCodes.ProviderModelNotFound,
            ProviderErrorKind.RateLimited => AIErrorCodes.ProviderRateLimited,
            ProviderErrorKind.UpstreamServerError => AIErrorCodes.ProviderServerError,
            ProviderErrorKind.ContentFilterBlocked => AIErrorCodes.ProviderContentFiltered,
            ProviderErrorKind.ContextLengthExceeded => AIErrorCodes.ProviderContextLengthExceeded,
            _ => AIErrorCodes.ProviderInvalidRequest,
        };
        return new AIException(message, code, details: new AIExceptionOptions { StatusCode = statusCode, IsRetryable = ProviderErrors.IsRetryable(classified.Reason), RetryAfterSeconds = classified.RetryAfter });
    }

    // The Retry-After header as the text the classifier reads: seconds, or an HTTP date.
    private static string? RetryAfterText(System.Net.Http.Headers.RetryConditionHeaderValue? header) =>
        header is null ? null
        : header.Delta is { } delta ? ((long)Math.Ceiling(delta.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture)
        : header.Date?.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Decides what an HTTP error means and whether it should count against the provider's health.
    /// </summary>
    /// <param name="statusCode">
    /// The HTTP status. 0 means the call timed out.
    /// </param>
    /// <param name="responseBody">
    /// The response body, or <c>null</c>. Used to detect content filtering, context length errors
    /// and retry delays.
    /// </param>
    /// <param name="retryAfterHeader">
    /// The <c>Retry-After</c> header value (seconds or an HTTP date), or <c>null</c>.
    /// </param>
    /// <returns>
    /// The classification. Timeouts, rate limits and server errors count against the provider.
    /// Authentication, missing-model, content-filter and invalid-request errors do not.
    /// </returns>
    internal static ProviderErrorClassification ClassifyHttpError(int statusCode, string? responseBody = null, string? retryAfterHeader = null) =>
        ClassifyHttpError(statusCode, responseBody, retryAfterHeader, DateTimeOffset.UtcNow);

    /// <summary>
    /// Decides what an HTTP error means, reading an HTTP-date <c>Retry-After</c> against the given
    /// time.
    /// </summary>
    /// <param name="statusCode">
    /// The HTTP status. 0 means the call timed out.
    /// </param>
    /// <param name="responseBody">
    /// The response body, or <c>null</c>.
    /// </param>
    /// <param name="retryAfterHeader">
    /// The <c>Retry-After</c> header value (seconds or an HTTP date), or <c>null</c>.
    /// </param>
    /// <param name="now">
    /// The current time, to turn an HTTP date into seconds.
    /// </param>
    /// <returns>
    /// The classification. See the overload without <paramref name="now"/>.
    /// </returns>
    internal static ProviderErrorClassification ClassifyHttpError(int statusCode, string? responseBody, string? retryAfterHeader, DateTimeOffset now)
    {
        if (statusCode == 0)
            return new ProviderErrorClassification(ProviderErrorKind.Timeout, ShouldTripCircuitBreaker: true);
        if (statusCode is 401 or 403)
            return new ProviderErrorClassification(ProviderErrorKind.AuthFailed, ShouldTripCircuitBreaker: false);
        if (statusCode == 404)
            return new ProviderErrorClassification(ProviderErrorKind.ModelNotFound, ShouldTripCircuitBreaker: false);
        if (statusCode == 429)
        {
            var retry = ParseRetryAfterSeconds(retryAfterHeader, responseBody, now);
            return new ProviderErrorClassification(ProviderErrorKind.RateLimited, ShouldTripCircuitBreaker: true, RetryAfter: retry);
        }
        if (statusCode is >= 500 and <= 599)
            return new ProviderErrorClassification(ProviderErrorKind.UpstreamServerError, ShouldTripCircuitBreaker: true);

        if (statusCode == 400 && ClassifyBadRequestBody(responseBody) is { } fromBody)
            return fromBody;

        return new ProviderErrorClassification(ProviderErrorKind.InvalidRequest, ShouldTripCircuitBreaker: false);
    }

    private static ProviderErrorClassification? ClassifyBadRequestBody(string? responseBody)
    {
        var bodyLower = (responseBody ?? "").ToLowerInvariant();
        if (bodyLower.Contains("content_filter", StringComparison.Ordinal)
            || bodyLower.Contains("responsibleaipolicyviolation", StringComparison.Ordinal))
        {
            return new ProviderErrorClassification(ProviderErrorKind.ContentFilterBlocked, ShouldTripCircuitBreaker: false);
        }
        if (bodyLower.Contains("context length", StringComparison.Ordinal)
            || bodyLower.Contains("context_length_exceeded", StringComparison.Ordinal)
            || bodyLower.Contains("too many tokens", StringComparison.Ordinal)
            || bodyLower.Contains("maximum context", StringComparison.Ordinal)
            || bodyLower.Contains("prompt is too long", StringComparison.Ordinal))
        {
            return new ProviderErrorClassification(ProviderErrorKind.ContextLengthExceeded, ShouldTripCircuitBreaker: false);
        }
        if (bodyLower.Contains("does not exist", StringComparison.Ordinal)
            || bodyLower.Contains("model_not_found", StringComparison.Ordinal)
            || bodyLower.Contains("no such model", StringComparison.Ordinal)
            || bodyLower.Contains("not found", StringComparison.Ordinal)
            || bodyLower.Contains("unknown model", StringComparison.Ordinal))
        {
            return new ProviderErrorClassification(ProviderErrorKind.ModelNotFound, ShouldTripCircuitBreaker: false);
        }
        return null;
    }

    private static double RetryUnitSeconds(string unit) => unit.ToLowerInvariant() switch
    {
        "ms" or "millisecond" or "milliseconds" => 0.001,
        "min" or "mins" or "minute" or "minutes" => 60,
        "h" or "hr" or "hrs" or "hour" or "hours" => 3600,
        _ => 1,
    };

    private static int ClampRetryAfter(double seconds) => (int)Math.Min(seconds, MaxRetryAfterSeconds);

    internal static int? ParseRetryAfterSeconds(string? header, string? body, DateTimeOffset now)
    {
        var text = header?.Trim() ?? "";
        if (RetrySecondsRegex.IsMatch(text))
            return ClampRetryAfter(Math.Ceiling(double.Parse(text, CultureInfo.InvariantCulture)));
        if (text.Length > 0 && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at))
            return ClampRetryAfter(Math.Max(0, Math.Ceiling((at - now).TotalSeconds)));
        var m = RetryHintRegex.Match(body ?? "");
        if (!m.Success) return null;
        var value = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        return ClampRetryAfter(Math.Ceiling(m.Groups[2].Success ? value * RetryUnitSeconds(m.Groups[2].Value) : value));
    }
}
