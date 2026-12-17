using System.Text;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private ProviderCallbacks CreateAzureOpenAICallbacks(
        string name,
        Uri? endpoint,
        string deploymentName,
        string? apiKey,
        Func<CancellationToken, Task<string>>? accessTokenProvider,
        string? apiVersion = null,
        double? temperature = null,
        int? seed = null)
    {
        async Task<HttpResponseMessage> SendAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, bool stream, CancellationToken ct)
        {
            if (endpoint is null || (apiKey is null && accessTokenProvider is null))
            {
                throw new AIException(
                    $"Provider '{name}' (azure) requires an endpoint and apiKey/credential or an explicit callback to execute live requests.", AIErrorCodes.ProviderCredentialsMissing);
            }
            var effectiveApiVersion = string.IsNullOrWhiteSpace(apiVersion) ? "2024-10-21" : apiVersion;
            var baseUrl = endpoint.ToString().TrimEnd('/');
            var url = $"{baseUrl}/openai/deployments/{Uri.EscapeDataString(deploymentName)}/chat/completions?api-version={Uri.EscapeDataString(effectiveApiVersion)}";

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                req.Headers.TryAddWithoutValidation("api-key", apiKey);
            }
            else if (accessTokenProvider is { } tokenFactory)
            {
                var token = await tokenFactory(ct).ConfigureAwait(false);
                req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {token}");
            }

            var payload = BuildOpenAIChatPayload("azure", deploymentName, messages, tools, includeModel: false, outputSchemaJson: ModelCallScopes.OutputSchemaJson, temperature: temperature, seed: seed, stream: stream, isReasoningBlocked: IsReasoningBlocked(name), strict: StrictOutputFor("azure", name), temperatureBlocked: TemperatureBlocked("azure", name, deploymentName));
            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            return await SendToProviderAsync(name, "azure", req, ct, stream ? HttpCompletionOption.ResponseHeadersRead : HttpCompletionOption.ResponseContentRead).ConfigureAwait(false);
        }

        return new ProviderCallbacks(
            async (messages, tools, ct) =>
            {
                using var res = await SendAsync(messages, tools, false, ct).ConfigureAwait(false);
                var body = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                if (!res.IsSuccessStatusCode)
                {
                    if (IsContentFilterHttpError((int)res.StatusCode, body))
                        return new ModelTurn(FailureReason: RunFailureKind.PolicyBlocked, FinishReason: FinishReason.ContentFilter);
                    throw ProviderWireNormalizer.CreateHttpException($"Azure OpenAI provider '{name}'", (int)res.StatusCode, body, [apiKey], res.Headers.RetryAfter);
                }
                return WithResponse("azure", ParseChatCompletionsResponse(body, "azure"), res);
            },
            (messages, tools, ct) => StreamAnswerAsync("azure", $"Azure OpenAI provider '{name}'", [apiKey], true, streamCt => SendAsync(messages, tools, true, streamCt), json => ParseChatCompletionsResponse(json, "azure"), ct));
    }
}
