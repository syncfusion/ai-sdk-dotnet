namespace Syncfusion.AI.Providers;

/// <summary>
/// The settings of an OpenAI embedding model, for <see cref="EmbeddingModel.OpenAI"/>.
/// </summary>
/// <remarks>
/// <see cref="ModelId"/> is <c>required</c>: leaving it out is a compile error.
/// </remarks>
/// <example>
/// <code>
/// var model = EmbeddingModel.OpenAI(new OpenAIEmbeddingOptions
/// {
///     ModelId = "text-embedding-3-small",
///     ApiKey = apiKey,
/// });
/// var vectors = await model.EmbedAsync(["a", "b"]);
/// </code>
/// </example>
/// <seealso cref="EmbeddingModel"/>
/// <seealso cref="AzureOpenAIEmbeddingOptions"/>
public sealed class OpenAIEmbeddingOptions
{
    /// <summary>
    /// Gets the embedding model, such as <c>text-embedding-3-small</c>.
    /// </summary>
    /// <seealso cref="ApiKey"/>
    public required string ModelId { get; init; }

    /// <summary>
    /// Gets the name the model reports as its provider. Default: <c>openai</c>.
    /// </summary>
    /// <seealso cref="ModelId"/>
    public string Name { get; init; } = "openai";

    /// <summary>
    /// Gets the API key, or <c>null</c> when <see cref="Endpoint"/> needs none. Treat it as a
    /// secret. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="Endpoint"/>
    public string? ApiKey { get; init; }

    /// <summary>
    /// Gets an OpenAI-compatible address, or <c>null</c> for the default. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="ApiKey"/>
    public Uri? Endpoint { get; init; }

    /// <summary>
    /// Gets the vector size to request, or <c>null</c> for the model default. Default:
    /// <c>null</c>.
    /// </summary>
    /// <seealso cref="ModelId"/>
    public int? Dimensions { get; init; }

    /// <summary>
    /// Gets the HTTP client used for the requests, or <c>null</c> for a shared one. Default:
    /// <c>null</c>.
    /// </summary>
    /// <seealso cref="Endpoint"/>
    public HttpClient? HttpClient { get; init; }
}
