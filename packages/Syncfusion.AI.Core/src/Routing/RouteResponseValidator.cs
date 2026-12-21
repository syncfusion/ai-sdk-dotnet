using System.Globalization;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Checks whether a model answer is usable before it is returned to the caller.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// // A stream can move to another provider only before its first byte is sent.
/// var progress = RouteStreamProgress.BeforeFirstByte;
/// Console.WriteLine(RouteResponseValidator.CanFailoverStream(progress));
/// // True
/// Console.WriteLine(RouteResponseValidator.CanFailoverStream(RouteStreamProgress.AfterFirstByte));
/// // False
/// </code>
/// </example>
/// <seealso cref="RouteExecutor"/>
public static class RouteResponseValidator
{
    /// <summary>
    /// Checks whether a stream can still move to another deployment.
    /// </summary>
    /// <param name="progress">
    /// Whether the caller has already received part of the answer.
    /// </param>
    /// <returns>
    /// <c>true</c> only when nothing has been sent yet.
    /// </returns>
    /// <seealso cref="RouteResponseValidator"/>
    /// <seealso cref="RouteStreamProgress"/>
    public static bool CanFailoverStream(RouteStreamProgress progress) => progress == RouteStreamProgress.BeforeFirstByte;

    /// <summary>
    /// Checks a model answer.
    /// </summary>
    /// <param name="content">
    /// The answer text, or <c>null</c>.
    /// </param>
    /// <param name="settings">
    /// Tool calls, finish reason, token counts and the JSON the content must be, or <c>null</c> for
    /// none.
    /// </param>
    /// <returns>
    /// Not valid when there is no content and no tool call (unless the model stopped for length or
    /// content filtering),
    /// when the model stopped for length after using under a tenth of the limit, when required JSON
    /// is missing or invalid,
    /// or when a required property is missing. Otherwise valid.
    /// </returns>
    /// <seealso cref="RouteResponseValidator"/>
    /// <seealso cref="RouteResponseValidationResult"/>
    /// <seealso cref="RouteResponseOptions"/>
    public static RouteResponseValidationResult Validate(string? content, RouteResponseOptions? settings = null)
    {
        var toolCallsJson = settings?.ToolCallsJson;
        var finishReason = settings?.FinishReason;
        var maxTokens = settings?.MaxTokens;
        var completionTokens = settings?.CompletionTokens;
        var requiresJson = settings?.ShouldRequireJson == true;
        var requiredJsonProperties = settings?.RequiredJsonProperties;
        if (string.IsNullOrWhiteSpace(content) && string.IsNullOrWhiteSpace(toolCallsJson))
        {
            var normFinish = (finishReason ?? "").ToLowerInvariant();
            if (normFinish is not ("length" or "content_filter"))
                return new RouteResponseValidationResult(false, "empty_response");
        }

        if (string.Equals(finishReason, "length", StringComparison.OrdinalIgnoreCase)
            && maxTokens is > 0
            && completionTokens is { } comp
            && comp < Math.Max(1, maxTokens.Value / 10))
        {
            return new RouteResponseValidationResult(false, "unexpected_length");
        }

        if (requiresJson || requiredJsonProperties is { Count: > 0 })
        {
            if (string.IsNullOrWhiteSpace(content))
                return new RouteResponseValidationResult(false, "invalid_json");
            try
            {
                using var doc = JsonDocument.Parse(content);
                if (requiredJsonProperties is { Count: > 0 })
                {
                    if (doc.RootElement.ValueKind != JsonValueKind.Object)
                        return new RouteResponseValidationResult(false, "schema_mismatch");
                    foreach (var req in requiredJsonProperties)
                    {
                        if (!doc.RootElement.TryGetProperty(req, out _))
                            return new RouteResponseValidationResult(false, "schema_mismatch");
                    }
                }
            }
            catch (JsonException)
            {
                return new RouteResponseValidationResult(false, "invalid_json");
            }
        }

        return new RouteResponseValidationResult(true);
    }
}
