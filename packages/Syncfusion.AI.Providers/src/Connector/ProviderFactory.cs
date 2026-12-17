// The AI service connector in Syncfusion.AI.Providers.
// Provides ProviderFactory, 7 built-in provider registrations,
// Direct Mode HTTP clients across all 7 built-in providers (OpenAI, Azure OpenAI, Anthropic,
// Gemini,
// AWS Bedrock, Ollama, Foundry Local) and Client Proxy Mode,
// and allowExternalGateway=false by default.

using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

/// <summary>
/// The settings for the AI service connector: which providers exist, which is the default, and how
/// requests are sent.
/// </summary>
/// <remarks>
/// <para>
/// Register one or more providers with the <c>Add…</c> methods. Each method builds a model function
/// for that provider
/// that sends HTTP requests, or accepts your own function through the <c>callback</c> argument.
/// </para>
/// <para>
/// API keys are held in memory only. Do not log them or write them to a run record.
/// </para>
/// </remarks>
/// <seealso cref="SfProviders"/>
/// <seealso cref="ProviderRecord"/>
internal sealed partial class ProviderFactory
{
    /// <summary>
    /// The provider kinds that have a built-in HTTP client: <c>openai</c>, <c>azure</c>,
    /// <c>anthropic</c>, <c>gemini</c>, <c>bedrock</c>, <c>ollama</c> and <c>foundry-local</c>.
    /// </summary>
    internal static readonly IReadOnlyList<string> BuiltinKinds =
    [
        "openai",
        "azure",
        "anthropic",
        "gemini",
        "bedrock",
        "ollama",
        "foundry-local",
    ];

    private static readonly HttpClient SharedHttp = new();

    private bool _explicitDefault;
    private string _defaultProvider = "default";

    /// <summary>
    /// Gets or sets the provider used when none is named. Until it is set, it is the first provider
    /// that was added.
    /// </summary>
    /// <seealso cref="ProviderFactory"/>
    public string DefaultProvider
    {
        get => _defaultProvider;
        set
        {
            _defaultProvider = value;
            _explicitDefault = true;
        }
    }

    /// <summary>
    /// Gets or sets the address of your own server that forwards model requests. Used by Client
    /// Proxy Mode.
    /// </summary>
    internal Uri? ProxyUri { get; set; }
    /// <summary>
    /// Gets or sets whether providers of kind <c>external-gateway</c> may be added. The default is
    /// <c>false</c>.
    /// </summary>
    /// <seealso cref="ProviderFactory"/>
    [System.Text.Json.Serialization.JsonPropertyName("allowExternalGateway")]
    public bool IsExternalGatewayAllowed { get; set; }
    /// <summary>
    /// Gets or sets the HTTP client used for model requests, or <c>null</c> to use a shared one.
    /// </summary>
    /// <seealso cref="ProviderFactory"/>
    public HttpClient? HttpClient { get; set; }
    /// <summary>
    /// Gets or sets a function that returns extra headers for proxy requests, such as a user token.
    /// Model API key headers are not allowed.
    /// </summary>
    internal Func<CancellationToken, Task<IReadOnlyDictionary<string, string>>>? HeadersProvider { get; set; }
    /// <summary>
    /// Gets or sets the function that sends a request through the proxy. Required when
    /// <see cref="ProxyUri"/> is used.
    /// </summary>
    internal Func<Uri, string, IReadOnlyDictionary<string, string>, IReadOnlyList<RunMessage>, CancellationToken, Task<ModelTurn>>? ProxyTransport { get; set; }
    /// <summary>
    /// Gets the registered chat providers, by name.
    /// </summary>
    internal IDictionary<string, ProviderRecord> Providers { get; } = new Dictionary<string, ProviderRecord>(StringComparer.Ordinal);
    /// <summary>
    /// Gets the registered embedding generators, by name.
    /// </summary>
    internal IDictionary<string, Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<float[]>>>> Embeddings { get; } = new Dictionary<string, Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<float[]>>>>(StringComparer.Ordinal);

    /// <summary>
    /// Registers a chat provider that you implement.
    /// </summary>
    /// <param name="name">
    /// Name used to look the provider up.
    /// </param>
    /// <param name="client">
    /// The function that calls the model.
    /// </param>
    /// <param name="capabilities">
    /// What the model can do, or <c>null</c> for the defaults.
    /// </param>
    /// <param name="modelId">
    /// Model identifier, or <c>null</c> to use <c>name-model</c>.
    /// </param>
    /// <param name="providerKind">
    /// Provider type. Defaults to <c>custom</c>.
    /// </param>
    /// <param name="isLocalOrOnPrem">
    /// <c>true</c> if the model is local or on premises, or <c>null</c> to treat <c>ollama</c>,
    /// <c>foundry-local</c> and <c>on-device</c> kinds as local.
    /// </param>
    /// <param name="streamingClient">
    /// The function that streams the model's answer, or <c>null</c>. Wrap an <c>IChatClient</c>
    /// streaming call in a function of this shape.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is empty or white space.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="client"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="AIException">
    /// The kind is <c>external-gateway</c> and <see cref="IsExternalGatewayAllowed"/> is
    /// <c>false</c>.
    /// </exception>
    /// <seealso cref="ProviderFactory"/>
    /// <seealso cref="ModelCapabilities"/>
    public void AddProvider(
        string name,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> client,
        ModelCapabilities? capabilities = null,
        string? modelId = null,
        string providerKind = "custom",
        bool? isLocalOrOnPrem = null,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>>? streamingClient = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(client);
        var kind = (providerKind ?? "custom").ToLowerInvariant();
        if (kind == "external-gateway" && !IsExternalGatewayAllowed)
            throw new AIException($"External gateway provider '{name}' requires AllowExternalGateway = true (SPEC-01 D10).", AIErrorCodes.ProviderGatewayStringBlocked);

        var local = isLocalOrOnPrem ?? (kind is "ollama" or "foundry-local" or "on-device");
        Register(new ProviderRecord(
            name,
            kind,
            modelId ?? $"{name}-model",
            local,
            Capabilities: capabilities ?? new ModelCapabilities(),
            ModelCallback: client,
            StreamingModelCallback: streamingClient));
    }

    /// <summary>
    /// Registers an OpenAI provider.
    /// </summary>
    /// <param name="name">
    /// Name used to look the provider up.
    /// </param>
    /// <param name="modelId">
    /// The model, such as <c>&lt;model-id&gt;</c>.
    /// </param>
    /// <param name="apiKey">
    /// The API key. Treat it as a secret.
    /// </param>
    /// <param name="endpoint">
    /// An OpenAI-compatible address, or <c>null</c> for the OpenAI default.
    /// </param>
    /// <param name="callback">
    /// Your own function to call instead of the built-in client, or <c>null</c>.
    /// </param>
    /// <param name="temperature">
    /// Sampling temperature, or <c>null</c> for the provider default.
    /// </param>
    /// <param name="seed">
    /// Sampling seed for repeatable output, or <c>null</c>.
    /// </param>
    /// <param name="capabilities">
    /// What the model can do, or <c>null</c> for the defaults.
    /// </param>
    /// <seealso cref="ProviderFactory"/>
    /// <seealso cref="ModelCapabilities"/>
    public void AddOpenAI(
        string name,
        string modelId,
        string? apiKey = null,
        Uri? endpoint = null,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? callback = null,
        double? temperature = null,
        int? seed = null,
        ModelCapabilities? capabilities = null)
    {
        ProviderRecord Make(string id)
        {
            var built = callback is null ? CreateOpenAICallbacks(name, "openai", id, apiKey, endpoint, temperature, seed) : null;
            return new ProviderRecord(
                name, "openai", id, IsLocalOrOnPremises: false, Endpoint: endpoint, Capabilities: capabilities ?? new ModelCapabilities(),
                ModelCallback: callback ?? built!.Complete, StreamingModelCallback: built?.Stream);
        }
        Register(Make(modelId), Make);
    }

    /// <summary>
    /// Registers an Azure OpenAI provider.
    /// </summary>
    /// <param name="name">
    /// Name used to look the provider up.
    /// </param>
    /// <param name="endpoint">
    /// The address of the Azure OpenAI resource.
    /// </param>
    /// <param name="deploymentName">
    /// The deployment to call.
    /// </param>
    /// <param name="apiKey">
    /// The API key, or <c>null</c> when <paramref name="accessTokenProvider"/> is set. Treat it as
    /// a
    /// secret.
    /// </param>
    /// <param name="accessTokenProvider">
    /// A function that returns an access token, or <c>null</c> when <paramref name="apiKey"/> is
    /// set.
    /// </param>
    /// <param name="callback">
    /// Your own function to call instead of the built-in client, or <c>null</c>.
    /// </param>
    /// <param name="apiVersion">
    /// The Azure API version, or <c>null</c> for the default.
    /// </param>
    /// <param name="temperature">
    /// Sampling temperature, or <c>null</c>.
    /// </param>
    /// <param name="seed">
    /// Sampling seed for repeatable output, or <c>null</c>.
    /// </param>
    /// <param name="capabilities">
    /// What the model can do, or <c>null</c> for the defaults.
    /// </param>
    /// <seealso cref="ProviderFactory"/>
    /// <seealso cref="ModelCapabilities"/>
    public void AddAzureOpenAI(
        string name,
        Uri endpoint,
        string deploymentName,
        string? apiKey = null,
        Func<CancellationToken, Task<string>>? accessTokenProvider = null,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? callback = null,
        string? apiVersion = null,
        double? temperature = null,
        int? seed = null,
        ModelCapabilities? capabilities = null)
    {
        ProviderRecord Make(string deployment)
        {
            var built = callback is null ? CreateAzureOpenAICallbacks(name, endpoint, deployment, apiKey, accessTokenProvider, apiVersion, temperature, seed) : null;
            return new ProviderRecord(
                name, "azure", deployment, IsLocalOrOnPremises: false, Endpoint: endpoint, DeploymentName: deployment, Capabilities: capabilities ?? new ModelCapabilities(),
                ModelCallback: callback ?? built!.Complete, StreamingModelCallback: built?.Stream);
        }
        Register(Make(deploymentName), Make);
    }

    /// <summary>
    /// Registers an Anthropic provider.
    /// </summary>
    /// <param name="name">
    /// Name used to look the provider up.
    /// </param>
    /// <param name="modelId">
    /// The model.
    /// </param>
    /// <param name="apiKey">
    /// The API key. Treat it as a secret.
    /// </param>
    /// <param name="endpoint">
    /// An alternative address, or <c>null</c> for the Anthropic default.
    /// </param>
    /// <param name="callback">
    /// Your own function to call instead of the built-in client, or <c>null</c>.
    /// </param>
    /// <param name="maxTokens">
    /// The most tokens the model may write in one answer, sent as <c>max_tokens</c>. <c>null</c>
    /// sends 4096.
    /// </param>
    /// <param name="apiVersion">
    /// The <c>anthropic-version</c> header value. <c>null</c> sends <c>2023-06-01</c>.
    /// </param>
    /// <param name="capabilities">
    /// What the model can do, or <c>null</c> for the defaults.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="maxTokens"/> is less than 1.
    /// </exception>
    /// <seealso cref="ProviderFactory"/>
    /// <seealso cref="ModelCapabilities"/>
    public void AddAnthropic(
        string name,
        string modelId,
        string? apiKey = null,
        Uri? endpoint = null,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? callback = null,
        int? maxTokens = null,
        string? apiVersion = null,
        ModelCapabilities? capabilities = null)
    {
        if (maxTokens is < 1)
            throw new ArgumentOutOfRangeException(nameof(maxTokens), maxTokens, "maxTokens must be at least 1.");
        ProviderRecord Make(string id)
        {
            var built = callback is null ? CreateAnthropicCallbacks(name, id, apiKey, endpoint, maxTokens ?? 4096, apiVersion ?? "2023-06-01") : null;
            return new ProviderRecord(
                name,
                "anthropic",
                id,
                IsLocalOrOnPremises: false,
                Endpoint: endpoint,
                Capabilities: capabilities ?? new ModelCapabilities(CanReason: true),
                ModelCallback: callback ?? built!.Complete,
                StreamingModelCallback: built?.Stream);
        }
        Register(Make(modelId), Make);
    }

    /// <summary>
    /// Registers a Google Gemini provider.
    /// </summary>
    /// <param name="name">
    /// Name used to look the provider up.
    /// </param>
    /// <param name="modelId">
    /// The model.
    /// </param>
    /// <param name="apiKey">
    /// The API key. Treat it as a secret.
    /// </param>
    /// <param name="endpoint">
    /// An alternative address, or <c>null</c> for the Gemini default.
    /// </param>
    /// <param name="callback">
    /// Your own function to call instead of the built-in client, or <c>null</c>.
    /// </param>
    /// <param name="capabilities">
    /// What the model can do, or <c>null</c> for the defaults.
    /// </param>
    /// <seealso cref="ProviderFactory"/>
    /// <seealso cref="ModelCapabilities"/>
    public void AddGemini(
        string name,
        string modelId,
        string? apiKey = null,
        Uri? endpoint = null,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? callback = null,
        ModelCapabilities? capabilities = null)
    {
        ProviderRecord Make(string id)
        {
            var built = callback is null ? CreateGeminiCallbacks(name, id, apiKey, endpoint) : null;
            return new ProviderRecord(
                name, "gemini", id, IsLocalOrOnPremises: false, Endpoint: endpoint, Capabilities: capabilities ?? new ModelCapabilities(),
                ModelCallback: callback ?? built!.Complete, StreamingModelCallback: built?.Stream);
        }
        Register(Make(modelId), Make);
    }

    /// <summary>
    /// Registers an AWS Bedrock provider.
    /// </summary>
    /// <param name="name">
    /// Name used to look the provider up.
    /// </param>
    /// <param name="modelId">
    /// The model.
    /// </param>
    /// <param name="region">
    /// The AWS region.
    /// </param>
    /// <param name="apiKey">
    /// A Bedrock API key, or <c>null</c> to sign requests with the access keys. Treat it as a
    /// secret.
    /// </param>
    /// <param name="accessKeyId">
    /// AWS access key identifier, or <c>null</c>.
    /// </param>
    /// <param name="secretAccessKey">
    /// AWS secret access key, or <c>null</c>. Treat it as a secret.
    /// </param>
    /// <param name="sessionToken">
    /// AWS session token for temporary credentials, or <c>null</c>.
    /// </param>
    /// <param name="endpoint">
    /// An alternative address, or <c>null</c> for the regional default.
    /// </param>
    /// <param name="callback">
    /// Your own function to call instead of the built-in client, or <c>null</c>.
    /// </param>
    /// <param name="capabilities">
    /// What the model can do, or <c>null</c> for the defaults.
    /// </param>
    /// <seealso cref="ProviderFactory"/>
    /// <seealso cref="ModelCapabilities"/>
    public void AddBedrock(
        string name,
        string modelId,
        string region,
        string? apiKey = null,
        string? accessKeyId = null,
        string? secretAccessKey = null,
        string? sessionToken = null,
        Uri? endpoint = null,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? callback = null,
        ModelCapabilities? capabilities = null)
    {
        ProviderRecord Make(string id)
        {
            var built = callback is null ? CreateBedrockCallbacks(name, id, region, apiKey, accessKeyId, secretAccessKey, sessionToken, endpoint) : null;
            return new ProviderRecord(
                name, "bedrock", id, IsLocalOrOnPremises: false, Endpoint: endpoint, Region: region, Capabilities: capabilities ?? new ModelCapabilities(),
                ModelCallback: callback ?? built!.Complete, StreamingModelCallback: built?.Stream);
        }
        Register(Make(modelId), Make);
    }

    /// <summary>
    /// Registers an Ollama provider. It is treated as a local model.
    /// </summary>
    /// <param name="name">
    /// Name used to look the provider up.
    /// </param>
    /// <param name="localEndpoint">
    /// The address of the Ollama server.
    /// </param>
    /// <param name="modelId">
    /// The model.
    /// </param>
    /// <param name="callback">
    /// Your own function to call instead of the built-in client, or <c>null</c>.
    /// </param>
    /// <param name="capabilities">
    /// What the model can do, or <c>null</c> for the defaults.
    /// </param>
    /// <seealso cref="ProviderFactory"/>
    /// <seealso cref="ModelCapabilities"/>
    public void AddOllama(
        string name,
        Uri localEndpoint,
        string modelId,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? callback = null,
        ModelCapabilities? capabilities = null)
    {
        ProviderRecord Make(string id)
        {
            var built = callback is null ? CreateOllamaCallbacks(name, localEndpoint, id) : null;
            return new ProviderRecord(
                name, "ollama", id, IsLocalOrOnPremises: true, Endpoint: localEndpoint, Capabilities: capabilities ?? new ModelCapabilities(CanChooseTool: false),
                ModelCallback: callback ?? built!.Complete, StreamingModelCallback: built?.Stream);
        }
        Register(Make(modelId), Make);
    }

    /// <summary>
    /// Registers a Foundry Local provider. It is treated as a local model.
    /// </summary>
    /// <param name="name">
    /// Name used to look the provider up.
    /// </param>
    /// <param name="localEndpoint">
    /// The address of the Foundry Local server.
    /// </param>
    /// <param name="modelId">
    /// The model.
    /// </param>
    /// <param name="apiKey">
    /// An API key if the server needs one, or <c>null</c>. Treat it as a secret.
    /// </param>
    /// <param name="callback">
    /// Your own function to call instead of the built-in client, or <c>null</c>.
    /// </param>
    /// <param name="capabilities">
    /// What the model can do, or <c>null</c> for the defaults.
    /// </param>
    /// <seealso cref="ProviderFactory"/>
    /// <seealso cref="ModelCapabilities"/>
    public void AddFoundryLocal(
        string name,
        Uri localEndpoint,
        string modelId,
        string? apiKey = null,
        Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>>? callback = null,
        ModelCapabilities? capabilities = null)
    {
        ProviderRecord Make(string id)
        {
            var built = callback is null ? CreateFoundryLocalCallbacks(name, localEndpoint, id, apiKey) : null;
            return new ProviderRecord(
                name, "foundry-local", id, IsLocalOrOnPremises: true, Endpoint: localEndpoint, Capabilities: capabilities ?? new ModelCapabilities(),
                ModelCallback: callback ?? built!.Complete, StreamingModelCallback: built?.Stream);
        }
        Register(Make(modelId), Make);
    }

    /// <summary>
    /// Registers an embedding generator that you implement.
    /// </summary>
    /// <param name="name">
    /// Name used to look the generator up.
    /// </param>
    /// <param name="generator">
    /// The function that turns texts into vectors.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is empty or white space.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="generator"/> is <c>null</c>.
    /// </exception>
    /// <param name="modelId">
    /// The embedding model id reported by <c>EmbeddingModel.ModelId</c>, or <c>null</c> to use the
    /// name.
    /// </param>
    /// <param name="maxEmbeddingsPerCall">
    /// The most values one call takes, or <c>null</c> for no limit.
    /// </param>
    /// <param name="retry">
    /// How to wait between retries of <c>Embeddings.EmbedAsync</c>, or <c>null</c> for the
    /// defaults.
    /// </param>
    /// <param name="sleep">
    /// Waits between retries, or <c>null</c> for the default wait. Tests inject it.
    /// </param>
    /// <seealso cref="ProviderFactory"/>
    public void AddEmbeddingModel(
        string name,
        Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<float[]>>> generator,
        string? modelId = null,
        int? maxEmbeddingsPerCall = null,
        EmbeddingRetryOptions? retry = null,
        Func<TimeSpan, CancellationToken, Task>? sleep = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(generator);
        Embeddings[name] = generator;
        EmbeddingRegistrations[name] = new EmbeddingRegistration(
            "custom", modelId ?? name, maxEmbeddingsPerCall, async (values, _, ct) => new EmbeddingCallResult(await generator(values, ct).ConfigureAwait(false)), retry, sleep);
    }
}
