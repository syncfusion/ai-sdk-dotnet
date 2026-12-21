namespace Syncfusion.AI.Contract;

/// <summary>
/// The optional facts about a failure that <see cref="AIException"/> carries.
/// </summary>
/// <example>
/// <code>
/// var ex = new AIException("slow down", AIErrorCodes.ProviderRateLimited,
///     details: new AIExceptionOptions { StatusCode = 429, IsRetryable = true, RetryAfterSeconds =
/// 7 });
/// </code>
/// </example>
/// <seealso cref="AIException"/>
public sealed class AIExceptionOptions
{
    /// <summary>
    /// The HTTP status of a provider failure; <c>0</c> for a timeout or network failure; otherwise
    /// <c>null</c>. Defaults to <c>null</c>.
    /// </summary>
    /// <seealso cref="AIExceptionOptions"/>
    public int? StatusCode { get; init; }

    /// <summary>
    /// Whether the same call may succeed later. Defaults to <c>false</c>.
    /// </summary>
    /// <seealso cref="AIExceptionOptions"/>
    public bool IsRetryable { get; init; }

    /// <summary>
    /// Seconds the provider asked the caller to wait, or <c>null</c>. Defaults to <c>null</c>.
    /// </summary>
    /// <seealso cref="AIExceptionOptions"/>
    public int? RetryAfterSeconds { get; init; }

    /// <summary>
    /// The result of the run that failed, or <c>null</c> for errors that do not come from a run.
    /// Defaults to <c>null</c>.
    /// </summary>
    /// <seealso cref="AIExceptionOptions"/>
    public RunResult? Result { get; init; }
}
