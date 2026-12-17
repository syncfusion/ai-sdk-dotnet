namespace Syncfusion.AI.Core;

/// <summary>
/// What <see cref="RouteResponseValidator.Validate"/> checks a model answer against.
/// </summary>
/// <example>
/// <code>
/// var result = RouteResponseValidator.Validate("{\"a\":1}", new RouteResponseOptions {
/// ShouldRequireJson = true });
/// </code>
/// </example>
/// <seealso cref="RouteResponseValidator"/>
/// <seealso cref="RouteExecutor"/>
public sealed class RouteResponseOptions
{
    /// <summary>
    /// Tool calls from the model as JSON, or <c>null</c>.
    /// </summary>
    /// <seealso cref="RouteResponseOptions"/>
    public string? ToolCallsJson { get; init; }

    /// <summary>
    /// Why the model stopped, or <c>null</c>.
    /// </summary>
    /// <seealso cref="RouteResponseOptions"/>
    public string? FinishReason { get; init; }

    /// <summary>
    /// The response limit that was set, or <c>null</c>.
    /// </summary>
    /// <seealso cref="RouteResponseOptions"/>
    public int? MaxTokens { get; init; }

    /// <summary>
    /// Tokens the response used, or <c>null</c>.
    /// </summary>
    /// <seealso cref="RouteResponseOptions"/>
    public int? CompletionTokens { get; init; }

    /// <summary>
    /// Whether the content must be valid JSON. Defaults to <c>false</c>.
    /// </summary>
    /// <seealso cref="RouteResponseOptions"/>
    public bool ShouldRequireJson { get; init; }

    /// <summary>
    /// Properties the JSON content must contain, or <c>null</c>.
    /// </summary>
    /// <seealso cref="RouteResponseOptions"/>
    public IReadOnlyList<string>? RequiredJsonProperties { get; init; }
}
