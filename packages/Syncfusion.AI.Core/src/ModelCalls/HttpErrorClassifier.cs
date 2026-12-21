using System.Globalization;
using System.Text.RegularExpressions;

namespace Syncfusion.AI.Core;

internal static class HttpErrorClassifier
{
    internal static HttpErrorClassification Classify(int statusCode, string? responseBody = null, string? retryAfterHeader = null, DateTimeOffset? now = null)
    {
        if (statusCode == 0)
            return new HttpErrorClassification(HttpErrorReason.Timeout, ShouldTripCircuitBreaker: true);
        if (statusCode is 401 or 403)
            return new HttpErrorClassification(HttpErrorReason.AuthFailed, ShouldTripCircuitBreaker: false);
        if (statusCode == 404)
            return new HttpErrorClassification(HttpErrorReason.ModelNotFound, ShouldTripCircuitBreaker: false);
        if (statusCode == 429)
        {
            var retry = ParseRetryAfterSeconds(retryAfterHeader, responseBody, now ?? DateTimeOffset.UtcNow);
            return new HttpErrorClassification(HttpErrorReason.RateLimited, ShouldTripCircuitBreaker: true, RetryAfterSeconds: retry);
        }
        if (statusCode is >= 500 and <= 599)
            return new HttpErrorClassification(HttpErrorReason.Upstream5xx, ShouldTripCircuitBreaker: true);

        if (statusCode == 400)
        {
            var bodyLower = (responseBody ?? "").ToLowerInvariant();
            if (bodyLower.Contains("content_filter", StringComparison.Ordinal)
                || bodyLower.Contains("responsibleaipolicyviolation", StringComparison.Ordinal))
            {
                return new HttpErrorClassification(HttpErrorReason.ContentFilterBlocked, ShouldTripCircuitBreaker: false);
            }
            if (bodyLower.Contains("context length", StringComparison.Ordinal)
                || bodyLower.Contains("context_length_exceeded", StringComparison.Ordinal)
                || bodyLower.Contains("too many tokens", StringComparison.Ordinal)
                || bodyLower.Contains("maximum context", StringComparison.Ordinal)
                || bodyLower.Contains("prompt is too long", StringComparison.Ordinal))
            {
                return new HttpErrorClassification(HttpErrorReason.ContextLengthExceeded, ShouldTripCircuitBreaker: false);
            }
            if (bodyLower.Contains("does not exist", StringComparison.Ordinal)
                || bodyLower.Contains("model_not_found", StringComparison.Ordinal)
                || bodyLower.Contains("no such model", StringComparison.Ordinal)
                || bodyLower.Contains("not found", StringComparison.Ordinal)
                || bodyLower.Contains("unknown model", StringComparison.Ordinal))
            {
                return new HttpErrorClassification(HttpErrorReason.ModelNotFound, ShouldTripCircuitBreaker: false);
            }
        }

        return new HttpErrorClassification(HttpErrorReason.InvalidRequest, ShouldTripCircuitBreaker: false);
    }

    // A whole number of seconds, rounded up, or null. The header is seconds ("120") or an HTTP
    // date; without one, the body is
    // searched for "try again in 1.2s" / "850ms" or "retry-after: 30". Taking the first small
    // number instead read "gpt-4" as 4
    // seconds and a date's day of the month as the wait.
    private static readonly Regex RetrySecondsRegex = new(@"^\d+(\.\d+)?$", RegexOptions.CultureInvariant);
    private static readonly Regex RetryHintRegex = new(@"(?:try again in|retry[-\s]?after[:\s])\s*(\d+(?:\.\d+)?)\s*(milliseconds?|ms|seconds?|secs?|s|minutes?|mins?|hours?|hrs?|h)?(?![A-Za-z])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static double RetryUnitSeconds(string unit) => unit.ToLowerInvariant() switch
    {
        "ms" or "millisecond" or "milliseconds" => 0.001,
        "min" or "mins" or "minute" or "minutes" => 60,
        "h" or "hr" or "hrs" or "hour" or "hours" => 3600,
        _ => 1,
    };

    internal static int? ParseRetryAfterSeconds(string? header, string? body, DateTimeOffset now)
    {
        var text = header?.Trim() ?? "";
        if (RetrySecondsRegex.IsMatch(text))
            return (int)Math.Ceiling(double.Parse(text, CultureInfo.InvariantCulture));
        if (text.Length > 0 && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at))
            return Math.Max(0, (int)Math.Ceiling((at - now).TotalSeconds));
        var m = RetryHintRegex.Match(body ?? "");
        if (!m.Success) return null;
        var value = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        return (int)Math.Ceiling(m.Groups[2].Success ? value * RetryUnitSeconds(m.Groups[2].Value) : value);
    }
}
