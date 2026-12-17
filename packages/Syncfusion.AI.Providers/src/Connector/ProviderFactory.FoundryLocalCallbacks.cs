using System.Text;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private ProviderCallbacks CreateFoundryLocalCallbacks(
        string name,
        Uri? localEndpoint,
        string modelId,
        string? apiKey)
    {
        async Task<HttpResponseMessage> SendAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, bool stream, CancellationToken ct)
        {
            if (localEndpoint is null)
            {
                throw new AIException(
                    $"Provider '{name}' (foundry-local) requires a localEndpoint URI or an explicit IChatClient/callback.", AIErrorCodes.ProviderCredentialsMissing);
            }
            var baseUrl = localEndpoint.ToString().TrimEnd('/');
            string url;
            if (baseUrl.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
            {
                url = baseUrl;
            }
            else if (baseUrl.EndsWith("/v1", StringComparison.OrdinalIgnoreCase))
            {
                url = $"{baseUrl}/chat/completions";
            }
            else
            {
                url = $"{baseUrl}/v1/chat/completions";
            }

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            if (!string.IsNullOrWhiteSpace(apiKey))
                req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {apiKey}");

            // Foundry Local ignores response_format json_schema, so the schema also goes in the
            // system message (as for Anthropic and Bedrock).
            string payload;
            using (ModelCallScopes.EnterInstructions(WithJsonReply(ModelCallScopes.Instructions, ModelCallScopes.OutputSchemaJson)))
                payload = BuildOpenAIChatPayload("foundry-local", modelId, messages, tools, includeModel: true, outputSchemaJson: ModelCallScopes.OutputSchemaJson, stream: stream, isReasoningBlocked: IsReasoningBlocked(name), strict: StrictOutputFor("foundry-local", name), temperatureBlocked: TemperatureBlocked("foundry-local", name, modelId));
            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
            return await SendToProviderAsync(name, "foundry-local", req, ct, stream ? HttpCompletionOption.ResponseHeadersRead : HttpCompletionOption.ResponseContentRead).ConfigureAwait(false);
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
                    throw ProviderWireNormalizer.CreateHttpException($"Foundry Local provider '{name}'", (int)res.StatusCode, body, [apiKey], res.Headers.RetryAfter);
                }
                return WithResponse("foundry-local", ParseChatCompletionsResponse(body, "foundry-local"), res);
            },
            (messages, tools, ct) => StreamAnswerAsync("foundry-local", $"Foundry Local provider '{name}'", [apiKey], true, streamCt => SendAsync(messages, tools, true, streamCt), json => ParseChatCompletionsResponse(json, "foundry-local"), ct));
    }
}
