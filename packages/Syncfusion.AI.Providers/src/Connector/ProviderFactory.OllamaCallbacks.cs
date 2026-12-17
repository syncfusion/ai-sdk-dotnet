using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private ProviderCallbacks CreateOllamaCallbacks(
        string name,
        Uri? localEndpoint,
        string modelId)
    {
        async Task<HttpResponseMessage> SendAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, bool stream, CancellationToken ct)
        {
            if (localEndpoint is null)
                throw new AIException($"Provider '{name}' (ollama) requires a localEndpoint URI.", AIErrorCodes.ProviderCredentialsMissing);

            var baseUrl = localEndpoint.ToString().TrimEnd('/');
            var url = baseUrl.EndsWith("/api/chat", StringComparison.OrdinalIgnoreCase)
                ? baseUrl
                : $"{baseUrl}/api/chat";

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            var wireMessages = ToWireMessages(messages);
            var wireTools = ToWireTools(tools);
            var bodyObj = new Dictionary<string, object?>
            {
                ["model"] = modelId,
                ["stream"] = stream,
                ["messages"] = wireMessages,
            };
            if (wireTools is not null)
                bodyObj["tools"] = wireTools;
            // Ollama's native /api/chat takes the JSON schema in "format" (the TypeScript connector
            // sends the same).
            if (!string.IsNullOrWhiteSpace(ModelCallScopes.OutputSchemaJson))
                bodyObj["format"] = JsonDocument.Parse(ModelCallScopes.OutputSchemaJson).RootElement.Clone();
            else if (ModelCallScopes.IsJsonOutput)
                bodyObj["format"] = "json";

            var ollamaBody = WithGroupedSettings(MergeProviderOptions("ollama", JsonSerializer.Serialize(bodyObj)), "options", "temperature", "num_predict", TemperatureBlocked("ollama", name, modelId));
            ApplyReasoning(ollamaBody, "ollama", modelId, IsReasoningBlocked(name));
            StrictOutputFor("ollama", name);
            ApplyToolChoice(ollamaBody, "ollama", wireTools is not null, hasToolTurns: false, toolsKey: "tools");
            ApplySampling(ollamaBody, "ollama");
            req.Content = new StringContent(ollamaBody.ToJsonString(), Encoding.UTF8, "application/json");
            return await SendToProviderAsync(name, "ollama", req, ct, stream ? HttpCompletionOption.ResponseHeadersRead : HttpCompletionOption.ResponseContentRead).ConfigureAwait(false);
        }

        return new ProviderCallbacks(
            async (messages, tools, ct) =>
            {
                using var res = await SendAsync(messages, tools, false, ct).ConfigureAwait(false);
                var body = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                if (!res.IsSuccessStatusCode)
                    throw ProviderWireNormalizer.CreateHttpException($"Ollama provider '{name}'", (int)res.StatusCode, body, null, res.Headers.RetryAfter);
                return WithResponse("ollama", ParseChatCompletionsResponse(body, "ollama"), res);
            },
            (messages, tools, ct) => StreamAnswerAsync("ollama", $"Ollama provider '{name}'", [], false, streamCt => SendAsync(messages, tools, true, streamCt), json => ParseChatCompletionsResponse(json, "ollama"), ct));
    }
}
