namespace Syncfusion.AI.Providers
{
    /// <summary>
    /// An embedding model. <c>SfProviders.EmbeddingModel()</c> returns it;
    /// <c>Embeddings.EmbedAsync</c> and <c>Embeddings.EmbedManyAsync</c> take it.
    /// </summary>
    /// <seealso cref="EmbeddingCallResult"/>
    public sealed class EmbeddingModel
    {
        private readonly Func<IReadOnlyList<string>, IReadOnlyDictionary<string, string>?, CancellationToken, Task<EmbeddingCallResult>> _doEmbed;

        /// <summary>
        /// Creates the model.
        /// </summary>
        /// <param name="provider">
        /// The name the model is registered under.
        /// </param>
        /// <param name="modelId">
        /// The embedding model id.
        /// </param>
        /// <param name="maxEmbeddingsPerCall">
        /// The most values one call takes, or <c>null</c> for no limit.
        /// </param>
        /// <param name="doEmbed">
        /// Sends one batch: the values, extra request headers or <c>null</c>, and a cancellation
        /// token.
        /// </param>
        /// <param name="retry">
        /// How to wait between retries, or <c>null</c> for the defaults.
        /// </param>
        /// <param name="sleep">
        /// Waits between retries, or <c>null</c> for <c>Task.Delay</c>. Tests inject it.
        /// </param>
        /// <seealso cref="EmbeddingCallResult"/>
        /// <seealso cref="EmbeddingRetryOptions"/>
        public EmbeddingModel(
            string provider,
            string modelId,
            int? maxEmbeddingsPerCall,
            Func<IReadOnlyList<string>, IReadOnlyDictionary<string, string>?, CancellationToken, Task<EmbeddingCallResult>> doEmbed,
            EmbeddingRetryOptions? retry = null,
            Func<TimeSpan, CancellationToken, Task>? sleep = null)
        {
            Provider = provider;
            ModelId = modelId;
            MaxEmbeddingsPerCall = maxEmbeddingsPerCall;
            _doEmbed = doEmbed ?? throw new ArgumentNullException(nameof(doEmbed));
            Retry = retry ?? new EmbeddingRetryOptions();
            Sleep = sleep;
        }

        /// <summary>
        /// Creates an OpenAI embedding model. It makes no network call until you embed.
        /// </summary>
        /// <param name="settings">
        /// The model, key and address.
        /// </param>
        /// <returns>
        /// The embedding model.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="settings"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <see cref="OpenAIEmbeddingOptions.ModelId"/> or
        /// <see cref="OpenAIEmbeddingOptions.Name"/>
        /// is blank.
        /// </exception>
        /// <seealso cref="OpenAIEmbeddingOptions"/>
        /// <seealso cref="AzureOpenAI"/>
        public static EmbeddingModel OpenAI(OpenAIEmbeddingOptions settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentException.ThrowIfNullOrWhiteSpace(settings.ModelId, nameof(settings.ModelId));
            var config = new ProviderFactory { HttpClient = settings.HttpClient };
            config.AddOpenAIEmbedding(settings.Name, settings.ModelId, settings.ApiKey, settings.Endpoint, settings.Dimensions);
            return new SfProviders(config).EmbeddingModel(settings.Name);
        }

        /// <summary>
        /// Creates an Azure OpenAI embedding model. It makes no network call until you embed.
        /// </summary>
        /// <param name="settings">
        /// The resource, deployment and credential.
        /// </param>
        /// <returns>
        /// The embedding model.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="settings"/> is <c>null</c>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// <see cref="AzureOpenAIEmbeddingOptions.DeploymentName"/> is blank, the endpoint is not
        /// absolute, or both or neither of <see cref="AzureOpenAIEmbeddingOptions.ApiKey"/> and
        /// <see cref="AzureOpenAIEmbeddingOptions.AccessTokenProvider"/> is set.
        /// </exception>
        /// <seealso cref="AzureOpenAIEmbeddingOptions"/>
        /// <seealso cref="OpenAI"/>
        public static EmbeddingModel AzureOpenAI(AzureOpenAIEmbeddingOptions settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(settings.Endpoint);
            ArgumentException.ThrowIfNullOrWhiteSpace(settings.DeploymentName, nameof(settings.DeploymentName));
            if (!settings.Endpoint.IsAbsoluteUri)
                throw new ArgumentException("The endpoint must be an absolute address.", nameof(settings));
            if (string.IsNullOrWhiteSpace(settings.ApiKey) == (settings.AccessTokenProvider is null))
                throw new ArgumentException("Set exactly one of ApiKey and AccessTokenProvider.", nameof(settings));
            var config = new ProviderFactory { HttpClient = settings.HttpClient };
            config.AddAzureOpenAIEmbedding(
                settings.Name, settings.Endpoint, settings.DeploymentName, settings.ApiKey, settings.AccessTokenProvider, settings.ApiVersion, settings.Dimensions);
            return new SfProviders(config).EmbeddingModel(settings.Name);
        }

        /// <summary>
        /// The name the model is registered under.
        /// </summary>
        /// <seealso cref="EmbeddingModel"/>
        public string Provider { get; }

        /// <summary>
        /// The embedding model id.
        /// </summary>
        /// <seealso cref="EmbeddingModel"/>
        public string ModelId { get; }

        /// <summary>
        /// The most values one call takes, or <c>null</c> for no limit.
        /// </summary>
        /// <seealso cref="EmbeddingModel"/>
        public int? MaxEmbeddingsPerCall { get; }

        /// <summary>
        /// How to wait between retries.
        /// </summary>
        /// <seealso cref="EmbeddingModel"/>
        /// <seealso cref="EmbeddingRetryOptions"/>
        public EmbeddingRetryOptions Retry { get; }

        /// <summary>
        /// Waits between retries, or <c>null</c> for the default wait.
        /// </summary>
        /// <seealso cref="EmbeddingModel"/>
        public Func<TimeSpan, CancellationToken, Task>? Sleep { get; }

        /// <summary>
        /// Embeds the values in one call, without retries.
        /// </summary>
        /// <param name="values">
        /// The texts.
        /// </param>
        /// <param name="cancellationToken">
        /// Cancels the call.
        /// </param>
        /// <returns>
        /// One vector for each text.
        /// </returns>
        /// <seealso cref="EmbeddingModel"/>
        public async Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> values, CancellationToken cancellationToken = default) =>
            (await _doEmbed(values, null, cancellationToken).ConfigureAwait(false)).Embeddings;

        /// <summary>
        /// Embeds the values in one call, without retries, and returns the usage, warnings and
        /// headers too.
        /// </summary>
        /// <param name="values">
        /// The texts.
        /// </param>
        /// <param name="headers">
        /// Extra request headers (the provider's own headers win), or <c>null</c>.
        /// </param>
        /// <param name="cancellationToken">
        /// Cancels the call.
        /// </param>
        /// <returns>
        /// The vectors and the call details.
        /// </returns>
        /// <seealso cref="EmbeddingModel"/>
        /// <seealso cref="EmbeddingCallResult"/>
        public Task<EmbeddingCallResult> DoEmbedAsync(IReadOnlyList<string> values, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
            _doEmbed(values, headers, cancellationToken);
    }
}
