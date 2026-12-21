using System.Text;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private ProviderCallbacks CreateOpenAICallbacks(
        string name,
        string kind,
        string modelId,
        string? apiKey,
        Uri? endpoint,
        double? temperature = null,
        int? seed = null)
    {
        async Task<HttpResponseMessage> SendAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, bool stream, CancellationToken ct)
        {
            if (endpoint is null && string.IsNullOrWhiteSpace(apiKey))
            {
                throw new AIException(
                    $"Provider '{name}' ({kind}) has no API key: set the apiKey option (for example from the OPENAI_API_KEY environment variable), or configure an endpoint, IChatClient or callback.", AIErrorCodes.ProviderCredentialsMissing);
            }
            var baseUrl = endpoint is not null
                ? endpoint.ToString().TrimEnd('/')
                : "https://api.openai.com/v1";
            var url = baseUrl.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
                ? baseUrl
                : $"{baseUrl}/chat/completions";

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            if (!string.IsNullOrWhiteSpace(apiKey))
                req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {apiKey}");

            var payload = BuildOpenAIChatPayload("openai", modelId, messages, tools, includeModel: true, outputSchemaJson: ModelCallScopes.OutputSchemaJson, temperature: temperature, seed: seed, stream: stream, isReasoningBlocked: IsReasoningBlocked(name), strict: StrictOutputFor("openai", name), temperatureBlocked: TemperatureBlocked("openai", name, modelId));
            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            return await SendToProviderAsync(name, kind, req, ct, stream ? HttpCompletionOption.ResponseHeadersRead : HttpCompletionOption.ResponseContentRead).ConfigureAwait(false);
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
                    throw ProviderWireNormalizer.CreateHttpException($"OpenAI provider '{name}'", (int)res.StatusCode, body, [apiKey], res.Headers.RetryAfter);
                }
                return WithResponse("openai", ParseChatCompletionsResponse(body, "openai"), res);
            },
            (messages, tools, ct) => StreamAnswerAsync("openai", $"OpenAI provider '{name}'", [apiKey], true, streamCt => SendAsync(messages, tools, true, streamCt), json => ParseChatCompletionsResponse(json, "openai"), ct));
    }
}
