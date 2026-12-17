// Coded SDK errors. Every code is listed in contract/schema/error-codes.json;
// a test fails when source throws a code that is missing there.

namespace Syncfusion.AI.Contract;

/// <summary>
/// An SDK error with a stable code and a link to the page that explains it. The message starts with
/// the text the SDK
/// used before codes existed, and the type derives from <c>InvalidOperationException</c>, so code
/// that catches
/// or matches on the old error keeps working.
/// </summary>
/// <example>
/// <code>
/// catch (AIException ex) when (ex.Code == AIErrorCodes.ProviderAuthRejected)
/// {
///     Console.WriteLine($"Check the API key: {ex.DocsUrl}");
/// }
/// </code>
/// </example>
/// <seealso cref="ToolErrorEvent"/>
/// <seealso cref="ErrorEvent"/>
/// <seealso cref="RunResult"/>
public class AIException : InvalidOperationException
{
    /// <summary>
    /// Where <see cref="DocsUrl"/> points by default: the production AI SDK guide.
    /// </summary>
    /// <seealso cref="AIException"/>
    public const string DefaultDocsBaseUrl = "https://help.syncfusion.com/ai-sdk/";

    private static string? s_docsBaseUrl = DefaultDocsBaseUrl;

    /// <summary>
    /// The base URL that <see cref="DocsUrl"/> on new exceptions starts with, for example an
    /// internal mirror of the guide.
    /// Set <c>null</c> to leave <see cref="DocsUrl"/> out. Defaults to
    /// <see cref="DefaultDocsBaseUrl"/>.
    /// </summary>
    /// <remarks>
    /// This is a process-wide setting: it applies to every exception created afterwards, in every
    /// thread.
    /// </remarks>
    /// <seealso cref="AIException"/>
    public static string? DocsBaseUrl
    {
        get => s_docsBaseUrl;
        set => s_docsBaseUrl = value is null ? null : value.EndsWith('/') ? value : value + "/";
    }

    /// <summary>
    /// Creates the exception.
    /// </summary>
    /// <param name="message">
    /// What went wrong.
    /// </param>
    /// <param name="code">
    /// A code from <see cref="AIErrorCodes.All"/>.
    /// </param>
    /// <param name="innerException">
    /// The error that caused this one, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="details">
    /// The status code, retry hints and run result, or <c>null</c> for none. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="code"/> is not a registered code.
    /// </exception>
    /// <seealso cref="RunResult"/>
    /// <seealso cref="AIExceptionOptions"/>
    public AIException(string message, string code, Exception? innerException = null, AIExceptionOptions? details = null)
        : base(message, innerException)
    {
        if (!AIErrorCodes.All.Contains(code))
            throw new ArgumentException($"'{code}' is not a registered error code.", nameof(code));
        Code = code;
        StatusCode = details?.StatusCode;
        IsRetryable = details?.IsRetryable == true;
        RetryAfterSeconds = details?.RetryAfterSeconds;
        Result = details?.Result;
        DocsUrl = s_docsBaseUrl is null ? null : s_docsBaseUrl + AIErrorCodes.GetDocsPath(code);
    }

    /// <summary>
    /// The result of the run that failed, so a caller can read <c>ex.Result.Record</c>. <c>null</c>
    /// for errors that do not come from a run.
    /// </summary>
    /// <seealso cref="AIException"/>
    /// <seealso cref="RunResult"/>
    public RunResult? Result { get; }

    /// <summary>
    /// The stable error code, such as <c>provider.auth_rejected</c>.
    /// </summary>
    /// <seealso cref="AIException"/>
    public string Code { get; }

    /// <summary>
    /// The guide page that explains the code, or <c>null</c> when <see cref="DocsBaseUrl"/> is
    /// <c>null</c>.
    /// </summary>
    /// <seealso cref="AIException"/>
    public string? DocsUrl { get; }

    /// <summary>
    /// The HTTP status of a provider failure, <c>0</c> for a timeout or network failure, or
    /// <c>null</c> for other errors.
    /// </summary>
    /// <seealso cref="AIException"/>
    public int? StatusCode { get; }

    /// <summary>
    /// <c>true</c> if the same call may succeed later: a rate limit, a server error or a timeout.
    /// </summary>
    /// <seealso cref="AIException"/>
    public bool IsRetryable { get; }

    /// <summary>
    /// Seconds the provider asked the caller to wait, from <c>Retry-After</c>, or <c>null</c>.
    /// </summary>
    /// <seealso cref="AIException"/>
    public int? RetryAfterSeconds { get; }
}
