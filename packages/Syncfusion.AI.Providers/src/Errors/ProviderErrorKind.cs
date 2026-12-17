namespace Syncfusion.AI.Providers;

/// <summary>
/// The reason a provider call failed.
/// </summary>
internal enum ProviderErrorKind
{
    /// <summary>
    /// The call did not finish in time.
    /// </summary>
    Timeout,
    /// <summary>
    /// The credentials were rejected.
    /// </summary>
    AuthFailed,
    /// <summary>
    /// The model does not exist.
    /// </summary>
    ModelNotFound,
    /// <summary>
    /// The provider is limiting the request rate.
    /// </summary>
    RateLimited,
    /// <summary>
    /// The provider had a server error.
    /// </summary>
    UpstreamServerError,
    /// <summary>
    /// The prompt is longer than the model accepts.
    /// </summary>
    ContextLengthExceeded,
    /// <summary>
    /// The provider's content filter blocked the request.
    /// </summary>
    ContentFilterBlocked,
    /// <summary>
    /// The request was not valid.
    /// </summary>
    InvalidRequest,
}
