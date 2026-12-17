using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Builds the redacted error text and error codes recorded for a failed model call.
/// </summary>
internal static class ModelErrorText
{
    /// <summary>
    /// Writes the span of a failed attempt of a retried model call.
    /// </summary>
    // A provider HTTP failure keeps only "<label> HTTP <status>": its body is the provider's answer
    // and can echo the prompt or
    // user data (RG-06 R8.9). Any other error keeps its credential-redacted message.
    private const int MaxErrorMessageLength = 2000;

    internal static string RecordErrorMessage(string text, string fallback)
    {
        var message = CredentialRedactor.Redact(text);
        if (message.Length > MaxErrorMessageLength) message = message[..MaxErrorMessageLength];
        return message.Length == 0 ? fallback : message;
    }

    internal static string? HttpClassCode(string errorClass) => errorClass switch
    {
        "Timeout" => AIErrorCodes.ProviderTimeout,
        "AuthFailed" => AIErrorCodes.ProviderAuthRejected,
        "ModelNotFound" => AIErrorCodes.ProviderModelNotFound,
        "RateLimited" => AIErrorCodes.ProviderRateLimited,
        "Upstream5xx" => AIErrorCodes.ProviderServerError,
        "ContentFilterBlocked" => AIErrorCodes.ProviderContentFiltered,
        "ContextLengthExceeded" => AIErrorCodes.ProviderContextLengthExceeded,
        "InvalidRequest" => AIErrorCodes.ProviderInvalidRequest,
        _ => null,
    };

    internal static string SpanErrorMessage(AIException error)
    {
        var head = error.StatusCode is > 0 ? System.Text.RegularExpressions.Regex.Match(error.Message, @"^(.*? HTTP \d{3}):") : null;
        return CredentialRedactor.Redact(head is { Success: true } ? head.Groups[1].Value : error.Message);
    }
}
