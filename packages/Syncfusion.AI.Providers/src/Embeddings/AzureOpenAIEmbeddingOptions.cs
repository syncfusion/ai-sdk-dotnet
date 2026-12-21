namespace Syncfusion.AI.Providers;

/// <summary>
/// The settings of an Azure OpenAI embedding model, for <see cref="EmbeddingModel.AzureOpenAI"/>.
/// </summary>
/// <remarks>
/// <see cref="Endpoint"/> and <see cref="DeploymentName"/> are <c>required</c>. Set exactly one of
/// <see cref="ApiKey"/> and <see cref="AccessTokenProvider"/>.
/// </remarks>
/// <example>
/// <code>
/// var model = EmbeddingModel.AzureOpenAI(new AzureOpenAIEmbeddingOptions
/// {
///     Endpoint = endpoint,
///     DeploymentName = "embeddings",
///     ApiKey = apiKey,
/// });
/// </code>
/// </example>
/// <seealso cref="EmbeddingModel"/>
/// <seealso cref="OpenAIEmbeddingOptions"/>
public sealed class AzureOpenAIEmbeddingOptions
{
    /// <summary>
    /// Gets the address of the Azure OpenAI resource.
    /// </summary>
    /// <seealso cref="DeploymentName"/>
    public required Uri Endpoint { get; init; }

    /// <summary>
    /// Gets the embedding deployment.
    /// </summary>
    /// <seealso cref="Endpoint"/>
    public required string DeploymentName { get; init; }

    /// <summary>
    /// Gets the name the model reports as its provider. Default: <c>azure</c>.
    /// </summary>
    /// <seealso cref="DeploymentName"/>
    public string Name { get; init; } = "azure";

    /// <summary>
    /// Gets the API key, or <c>null</c> when <see cref="AccessTokenProvider"/> is set. Treat it as
    /// a secret. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="AccessTokenProvider"/>
    public string? ApiKey { get; init; }

    /// <summary>
    /// Gets a function that returns an access token, or <c>null</c> when <see cref="ApiKey"/> is
    /// set. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="ApiKey"/>
    public Func<CancellationToken, Task<string>>? AccessTokenProvider { get; init; }

    /// <summary>
    /// Gets the Azure API version, or <c>null</c> for the default. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="Endpoint"/>
    public string? ApiVersion { get; init; }

    /// <summary>
    /// Gets the vector size to request, or <c>null</c> for the model default. Default:
    /// <c>null</c>.
    /// </summary>
    /// <seealso cref="DeploymentName"/>
    public int? Dimensions { get; init; }

    /// <summary>
    /// Gets the HTTP client used for the requests, or <c>null</c> for a shared one. Default:
    /// <c>null</c>.
    /// </summary>
    /// <seealso cref="Endpoint"/>
    public HttpClient? HttpClient { get; init; }
}
