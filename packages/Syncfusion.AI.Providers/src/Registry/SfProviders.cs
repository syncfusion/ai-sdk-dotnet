using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

/// <summary>
/// Looks up the embedding models that <see cref="ProviderFactory"/> holds. It is internal: the
/// public way to get an embedding model is <see cref="EmbeddingModel.OpenAI"/> or
/// <see cref="EmbeddingModel.AzureOpenAI"/>.
/// </summary>
/// <seealso cref="ProviderFactory"/>
internal sealed class SfProviders
{
    private readonly ProviderFactory _options;

    /// <summary>
    /// Creates the lookup.
    /// </summary>
    /// <param name="options">
    /// The settings.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="options"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="ProviderFactory"/>
    public SfProviders(ProviderFactory options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// Gets an embedding model.
    /// </summary>
    /// <param name="name">
    /// The generator, or <c>null</c> for the first registered one.
    /// </param>
    /// <returns>
    /// The embedding model.
    /// </returns>
    /// <exception cref="AIException">
    /// <c>provider.model_not_found</c>: no generator is registered for the name.
    /// </exception>
    /// <seealso cref="SfProviders"/>
    public EmbeddingModel EmbeddingModel(string? name = null)
    {
        var target = name ?? (_options.EmbeddingRegistrations.Count > 0 ? _options.EmbeddingRegistrations.Keys.First() : null);
        if (target is null || !_options.EmbeddingRegistrations.TryGetValue(target, out var reg))
            throw new AIException($"Embedding generator '{name ?? "(default)"}' is not registered.", AIErrorCodes.ProviderModelNotFound);
        return new EmbeddingModel(target, reg.ModelId, reg.MaxEmbeddingsPerCall, reg.Call, reg.Retry, reg.Sleep);
    }
}
