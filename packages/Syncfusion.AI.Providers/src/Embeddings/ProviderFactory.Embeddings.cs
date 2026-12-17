using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    /// <summary>
    /// Gets the embedding registrations behind <see cref="Embeddings"/>, by name.
    /// </summary>
    internal IDictionary<string, EmbeddingRegistration> EmbeddingRegistrations { get; } = new Dictionary<string, EmbeddingRegistration>(StringComparer.Ordinal);

    private void RegisterBuiltInEmbedding(
        string name,
        string kind,
        string modelId,
        Func<IReadOnlyList<string>, IReadOnlyDictionary<string, string>?, CancellationToken, Task<EmbeddingCallResult>> call)
    {
        Embeddings[name] = Simple(call);
        EmbeddingRegistrations[name] = new EmbeddingRegistration(kind, modelId, 2048, call, null, null);
    }

    /// <summary>
    /// Registers an OpenAI embedding generator.
    /// </summary>
    /// <param name="name">
    /// Name used to look the generator up.
    /// </param>
    /// <param name="modelId">
    /// The embedding model, such as <c>text-embedding-3-small</c>.
    /// </param>
    /// <param name="apiKey">
    /// The API key. Treat it as a secret.
    /// </param>
    /// <param name="endpoint">
    /// An OpenAI-compatible address, or <c>null</c> for the default.
    /// </param>
    /// <param name="dimensions">
    /// The vector size to request, or <c>null</c> for the model default.
    /// </param>
    /// <param name="generator">
    /// Your own function to use instead of the built-in client, or <c>null</c>.
    /// </param>
    /// <seealso cref="ProviderFactory"/>
    public void AddOpenAIEmbedding(
        string name,
        string modelId,
        string? apiKey = null,
        Uri? endpoint = null,
        int? dimensions = null,
        Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<float[]>>>? generator = null) =>
        RegisterEmbedding(name, "openai", modelId, generator, CreateOpenAIEmbeddingCall(name, modelId, apiKey, endpoint, dimensions));

    /// <summary>
    /// Registers an Azure OpenAI embedding generator.
    /// </summary>
    /// <param name="name">
    /// Name used to look the generator up.
    /// </param>
    /// <param name="endpoint">
    /// The address of the Azure OpenAI resource.
    /// </param>
    /// <param name="deploymentName">
    /// The embedding deployment.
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
    /// <param name="apiVersion">
    /// The Azure API version, or <c>null</c> for the default.
    /// </param>
    /// <param name="dimensions">
    /// The vector size to request, or <c>null</c> for the model default.
    /// </param>
    /// <param name="generator">
    /// Your own function to use instead of the built-in client, or <c>null</c>.
    /// </param>
    /// <seealso cref="ProviderFactory"/>
    public void AddAzureOpenAIEmbedding(
        string name,
        Uri endpoint,
        string deploymentName,
        string? apiKey = null,
        Func<CancellationToken, Task<string>>? accessTokenProvider = null,
        string? apiVersion = null,
        int? dimensions = null,
        Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<float[]>>>? generator = null) =>
        RegisterEmbedding(name, "azure", deploymentName, generator, CreateAzureOpenAIEmbeddingCall(name, endpoint, deploymentName, apiKey, accessTokenProvider, apiVersion, dimensions));

    private void RegisterEmbedding(
        string name,
        string kind,
        string modelId,
        Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<float[]>>>? generator,
        Func<IReadOnlyList<string>, IReadOnlyDictionary<string, string>?, CancellationToken, Task<EmbeddingCallResult>> builtIn)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (generator is null)
        {
            RegisterBuiltInEmbedding(name, kind, modelId, builtIn);
            return;
        }
        Embeddings[name] = generator;
        EmbeddingRegistrations[name] = new EmbeddingRegistration(
            kind, modelId, 2048, async (values, _, ct) => new EmbeddingCallResult(await generator(values, ct).ConfigureAwait(false)), null, null);
    }

    private Func<IReadOnlyList<string>, IReadOnlyDictionary<string, string>?, CancellationToken, Task<EmbeddingCallResult>> CreateOpenAIEmbeddingCall(
        string name,
        string modelId,
        string? apiKey,
        Uri? endpoint,
        int? dimensions) =>
        async (inputs, extraHeaders, ct) =>
        {
            if (endpoint is null && string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    $"Embedding provider '{name}' (openai) has no configured apiKey, endpoint, or generator callback.");
            }
            if (inputs is null || inputs.Count == 0)
                return new EmbeddingCallResult([]);

            var baseUrl = endpoint is not null
                ? endpoint.ToString().TrimEnd('/')
                : "https://api.openai.com/v1";
            var url = baseUrl.Contains("/embeddings", StringComparison.OrdinalIgnoreCase)
                ? baseUrl
                : baseUrl.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)
                    ? $"{baseUrl}/embeddings"
                    : $"{baseUrl}/v1/embeddings";

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            AddExtraHeaders(req, extraHeaders);
            if (!string.IsNullOrWhiteSpace(apiKey))
                req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {apiKey}");

            var bodyObj = new Dictionary<string, object?>
            {
                ["model"] = modelId,
                ["input"] = inputs,
            };
            if (dimensions.HasValue)
                bodyObj["dimensions"] = dimensions.Value;

            req.Content = new StringContent(JsonSerializer.Serialize(bodyObj), Encoding.UTF8, "application/json");
            using var res = await ActiveHttp.SendAsync(req, ct).ConfigureAwait(false);
            var body = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            if (!res.IsSuccessStatusCode)
                throw ProviderWireNormalizer.CreateHttpException($"OpenAI embedding provider '{name}'", (int)res.StatusCode, body, [apiKey], res.Headers.RetryAfter);
            return ToEmbeddingResult(body, res);
        };

    /// <summary>
    /// Adds caller-supplied request headers. The provider's own headers are added after, and win.
    /// </summary>
    private static void AddExtraHeaders(HttpRequestMessage req, IReadOnlyDictionary<string, string>? extra)
    {
        if (extra is null) return;
        foreach (var (key, value) in extra) req.Headers.TryAddWithoutValidation(key, value);
    }

    private static EmbeddingCallResult ToEmbeddingResult(string body, HttpResponseMessage res)
    {
        int? tokens = null;
        using (var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body))
        {
            if (doc.RootElement.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in new[] { "total_tokens", "prompt_tokens" })
                {
                    if (usage.TryGetProperty(field, out var n) && n.ValueKind == JsonValueKind.Number && n.TryGetInt32(out var count)) { tokens = count; break; }
                }
            }
        }
        var headers = ModelResponseMetadata.FilterHeaders(res.Headers.Concat(res.Content.Headers).Select(h => KeyValuePair.Create(h.Key, string.Join(", ", h.Value))));
        return new EmbeddingCallResult(ParseEmbeddingsResponse(body), tokens, null, headers.Count > 0 ? headers : null);
    }

    private static Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<float[]>>> Simple(
        Func<IReadOnlyList<string>, IReadOnlyDictionary<string, string>?, CancellationToken, Task<EmbeddingCallResult>> call) =>
        async (inputs, ct) => (await call(inputs, null, ct).ConfigureAwait(false)).Embeddings;

    private Func<IReadOnlyList<string>, IReadOnlyDictionary<string, string>?, CancellationToken, Task<EmbeddingCallResult>> CreateAzureOpenAIEmbeddingCall(
        string name,
        Uri? endpoint,
        string deploymentName,
        string? apiKey,
        Func<CancellationToken, Task<string>>? accessTokenProvider,
        string? apiVersion,
        int? dimensions) =>
        async (inputs, extraHeaders, ct) =>
        {
            if (endpoint is null || (apiKey is null && accessTokenProvider is null))
            {
                throw new InvalidOperationException(
                    $"Embedding provider '{name}' (azure) requires an endpoint and apiKey/credential or an explicit generator callback.");
            }
            if (inputs is null || inputs.Count == 0)
                return new EmbeddingCallResult([]);

            var effectiveApiVersion = string.IsNullOrWhiteSpace(apiVersion) ? "2023-05-15" : apiVersion.Trim();
            var baseUrl = endpoint.ToString().TrimEnd('/');
            string url;
            if (baseUrl.Contains("/embeddings", StringComparison.OrdinalIgnoreCase))
            {
                url = baseUrl.Contains("api-version=", StringComparison.OrdinalIgnoreCase)
                    ? baseUrl
                    : $"{baseUrl}{(baseUrl.Contains('?', StringComparison.Ordinal) ? "&" : "?")}api-version={Uri.EscapeDataString(effectiveApiVersion)}";
            }
            else
            {
                url = $"{baseUrl}/openai/deployments/{Uri.EscapeDataString(deploymentName)}/embeddings?api-version={Uri.EscapeDataString(effectiveApiVersion)}";
            }

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            AddExtraHeaders(req, extraHeaders);
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                req.Headers.TryAddWithoutValidation("api-key", apiKey);
            }
            else if (accessTokenProvider is { } tokenFactory)
            {
                var token = await tokenFactory(ct).ConfigureAwait(false);
                req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {token}");
            }

            var bodyObj = new Dictionary<string, object?>
            {
                ["input"] = inputs,
            };
            if (dimensions.HasValue)
                bodyObj["dimensions"] = dimensions.Value;

            req.Content = new StringContent(JsonSerializer.Serialize(bodyObj), Encoding.UTF8, "application/json");
            using var res = await ActiveHttp.SendAsync(req, ct).ConfigureAwait(false);
            var body = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            if (!res.IsSuccessStatusCode)
                throw ProviderWireNormalizer.CreateHttpException($"Azure OpenAI embedding provider '{name}'", (int)res.StatusCode, body, [apiKey], res.Headers.RetryAfter);
            return ToEmbeddingResult(body, res);
        };

    internal static IReadOnlyList<float[]> ParseEmbeddingsResponse(string responseJson)
    {
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(responseJson) ? "{}" : responseJson);
        var root = doc.RootElement;
        if (root.TryGetProperty("data", out var dataArr) && dataArr.ValueKind == JsonValueKind.Array)
        {
            var items = new List<(int Index, float[] Vector)>(dataArr.GetArrayLength());
            var fallbackIdx = 0;
            foreach (var item in dataArr.EnumerateArray())
            {
                var idx = item.TryGetProperty("index", out var idxEl) && idxEl.ValueKind == JsonValueKind.Number
                    ? idxEl.GetInt32()
                    : fallbackIdx;
                fallbackIdx++;
                if (item.TryGetProperty("embedding", out var embEl) && embEl.ValueKind == JsonValueKind.Array)
                {
                    var vec = new float[embEl.GetArrayLength()];
                    var k = 0;
                    foreach (var v in embEl.EnumerateArray())
                        vec[k++] = v.ValueKind == JsonValueKind.Number ? v.GetSingle() : 0f;
                    items.Add((idx, vec));
                }
            }
            return items.OrderBy(x => x.Index).Select(x => x.Vector).ToList();
        }
        return [];
    }

    /// <summary>
    /// What <see cref="SfProviders.EmbeddingModel"/> needs to build an
    /// <see cref="Contract.EmbeddingModel"/>.
    /// </summary>
    internal sealed record EmbeddingRegistration(
        string Kind,
        string ModelId,
        int? MaxEmbeddingsPerCall,
        Func<IReadOnlyList<string>, IReadOnlyDictionary<string, string>?, CancellationToken, Task<EmbeddingCallResult>> Call,
        EmbeddingRetryOptions? Retry,
        Func<TimeSpan, CancellationToken, Task>? Sleep);
}
