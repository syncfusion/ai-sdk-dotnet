using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The failures members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private static readonly System.Text.RegularExpressions.Regex HttpStatusRegex = new(
        @"\bHTTP\s+(\d{3})\b",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    private static readonly System.Text.RegularExpressions.Regex RetryAfterInlineRegex = new(
        @"retry[-\s]?after[:\s]+(\d{1,6})",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    private sealed record LiveModelFailureClassification(
        bool IsCancelled,
        bool IsRetryable,
        bool ShouldTripCircuitBreaker,
        string ErrorClass,
        int? StatusCode,
        int? RetryAfterSeconds,
        RunFailureKind TerminalFailureReason);

    private static bool HasFirstByteBeenSent(Exception ex)
    {
        if (ex.Data.Contains("FirstByteSent") && ex.Data["FirstByteSent"] is bool b && b)
            return true;
        if (ex.Data.Contains("firstByteSent") && ex.Data["firstByteSent"] is bool b2 && b2)
            return true;
        if (ex.Data.Contains("ChunksEmitted") && ex.Data["ChunksEmitted"] is int c && c > 0)
            return true;
        return false;
    }

    private static LiveModelFailureClassification ClassifyLiveModelException(Exception ex, CancellationToken callerToken, DateTimeOffset now)
    {
        if (ex is OperationCanceledException && callerToken.IsCancellationRequested)
        {
            return new LiveModelFailureClassification(
                IsCancelled: true,
                IsRetryable: false,
                ShouldTripCircuitBreaker: false,
                ErrorClass: "Cancelled",
                StatusCode: null,
                RetryAfterSeconds: null,
                TerminalFailureReason: RunFailureKind.Interrupted);
        }

        if (ex is TimeoutException || (ex is OperationCanceledException && !callerToken.IsCancellationRequested))
        {
            return new LiveModelFailureClassification(
                IsCancelled: false,
                IsRetryable: true,
                ShouldTripCircuitBreaker: true,
                ErrorClass: "Timeout",
                StatusCode: 504,
                RetryAfterSeconds: null,
                TerminalFailureReason: RunFailureKind.Timeout);
        }

        if (ex is AIException { StatusCode: { } aiStatus } aiEx)
        {
            var known = HttpErrorClassifier.Classify(aiStatus, null, aiEx.RetryAfterSeconds?.ToString(System.Globalization.CultureInfo.InvariantCulture), now);
            return new LiveModelFailureClassification(
                IsCancelled: false,
                IsRetryable: aiEx.IsRetryable,
                ShouldTripCircuitBreaker: known.ShouldTripCircuitBreaker,
                ErrorClass: known.Reason.ToString(),
                StatusCode: aiStatus == 0 ? null : aiStatus,
                RetryAfterSeconds: aiEx.RetryAfterSeconds ?? known.RetryAfterSeconds,
                TerminalFailureReason: known.Reason == HttpErrorReason.Timeout ? RunFailureKind.Timeout
                    : known.Reason == HttpErrorReason.ContentFilterBlocked ? RunFailureKind.PolicyBlocked
                    : RunFailureKind.ModelError);
        }

        var msg = ex.Message ?? "";
        int? statusCode = null;
        if (ex is System.Net.Http.HttpRequestException httpEx && httpEx.StatusCode.HasValue)
        {
            statusCode = (int)httpEx.StatusCode.Value;
        }
        else if (ex.Data.Contains("StatusCode") && ex.Data["StatusCode"] is int sc)
        {
            statusCode = sc;
        }
        else
        {
            var m = HttpStatusRegex.Match(msg);
            if (m.Success && int.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
            {
                statusCode = parsed;
            }
        }

        string? retryHeader = ex.Data.Contains("RetryAfter") ? ex.Data["RetryAfter"]?.ToString() : null;
        if (string.IsNullOrWhiteSpace(retryHeader))
        {
            var rm = RetryAfterInlineRegex.Match(msg);
            if (rm.Success)
                retryHeader = rm.Groups[1].Value;
        }

        if (statusCode.HasValue)
        {
            // The status in the message ("HTTP 429") is not a retry delay: leave it out of the body
            // the delay is read from.
            var classified = HttpErrorClassifier.Classify(statusCode.Value, HttpStatusRegex.Replace(msg, "", 1), retryHeader, now);
            var isRetryable = classified.Reason is HttpErrorReason.RateLimited or HttpErrorReason.Upstream5xx or HttpErrorReason.Timeout;
            var termReason = classified.Reason == HttpErrorReason.Timeout
                ? RunFailureKind.Timeout
                : classified.Reason == HttpErrorReason.ContentFilterBlocked
                    ? RunFailureKind.PolicyBlocked
                    : RunFailureKind.ModelError;
            return new LiveModelFailureClassification(
                IsCancelled: false,
                IsRetryable: isRetryable,
                ShouldTripCircuitBreaker: classified.ShouldTripCircuitBreaker,
                ErrorClass: classified.Reason.ToString(),
                StatusCode: statusCode.Value,
                RetryAfterSeconds: classified.RetryAfterSeconds,
                TerminalFailureReason: termReason);
        }

        return new LiveModelFailureClassification(
            IsCancelled: false,
            IsRetryable: false,
            ShouldTripCircuitBreaker: false,
            ErrorClass: "InvalidRequest",
            StatusCode: null,
            RetryAfterSeconds: null,
            TerminalFailureReason: RunFailureKind.ModelError);
    }

    /// <summary>
    /// The <c>error</c> of a run that failed on a model call: the classified code, HTTP status and
    /// retry hint.
    /// </summary>
    private static RunError ModelRunError(Exception? thrown, LiveModelFailureClassification classification)
    {
        var coded = thrown as AIException;
        var code = coded?.Code
            ?? (classification.StatusCode is not null ? ModelErrorText.HttpClassCode(classification.ErrorClass) : null)
            ?? AIErrorCodes.ProviderCallFailed;
        // A timeout has no HTTP answer; the classifier's 504 for it is not a status the provider
        // sent.
        var status = coded?.StatusCode ?? (classification.ErrorClass == "Timeout" ? null : classification.StatusCode);
        var message = coded is not null ? ModelErrorText.SpanErrorMessage(coded) : thrown?.Message ?? "";
        return new RunError(
            code,
            ModelErrorText.RecordErrorMessage(message, "The model call failed."),
            status is >= 100 and <= 599 ? status : null,
            coded?.IsRetryable);
    }

}
