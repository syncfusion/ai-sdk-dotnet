namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Why a run failed, as stored on the record.
    /// </summary>
    /// <param name="Code">
    /// The stable error code, such as <c>provider.rate_limited</c>.
    /// </param>
    /// <param name="Message">
    /// The redacted message, at most 2000 characters.
    /// </param>
    /// <param name="StatusCode">
    /// The HTTP status of a provider failure (100 to 599), or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="IsRetryable">
    /// Whether the same call may succeed later, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="RunRecord"/>
    public sealed record RunError(string Code, string Message, int? StatusCode = null, [property: System.Text.Json.Serialization.JsonPropertyName("retryable")] bool? IsRetryable = null);
}
