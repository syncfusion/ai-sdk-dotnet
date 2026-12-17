using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private static string AnthropicMessagesUrl(Uri? endpoint)
    {
        var baseUrl = endpoint is not null
            ? endpoint.ToString().TrimEnd('/')
            : "https://api.anthropic.com";
        return baseUrl.EndsWith("/v1/messages", StringComparison.OrdinalIgnoreCase)
            ? baseUrl
            : baseUrl.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)
                ? $"{baseUrl}/messages"
                : $"{baseUrl}/v1/messages";
    }

    private static List<Dictionary<string, object?>> AnthropicWireMessages(IReadOnlyList<RunMessage> messages)
    {
        var wireMessages = new List<Dictionary<string, object?>>(messages.Count);
        for (var i = 0; i < messages.Count; i++)
        {
            var m = messages[i];
            if (m.Role == RunMessageKind.Tool)
            {
                var toolUseId = m.ToolCallId ?? $"call-{i + 1}";
                var inputJson = string.IsNullOrWhiteSpace(m.ToolInputJson) ? "{}" : m.ToolInputJson;
                using var inputDoc = JsonDocument.Parse(inputJson);
                wireMessages.Add(new Dictionary<string, object?>
                {
                    ["role"] = "assistant",
                    ["content"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["type"] = "tool_use",
                            ["id"] = toolUseId,
                            ["name"] = m.ToolName ?? "tool",
                            ["input"] = inputDoc.RootElement.Clone(),
                        },
                    },
                });
                wireMessages.Add(new Dictionary<string, object?>
                {
                    ["role"] = "user",
                    ["content"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["type"] = "tool_result",
                            ["tool_use_id"] = toolUseId,
                            ["content"] = m.Text ?? "",
                        },
                    },
                });
            }
            else
            {
                wireMessages.Add(new Dictionary<string, object?>
                {
                    ["role"] = m.Role == RunMessageKind.Assistant ? "assistant" : "user",
                    ["content"] = m.Text ?? "",
                });
            }
        }
        return wireMessages;
    }

    private static List<Dictionary<string, object?>> AnthropicWireTools(IReadOnlyList<ToolDeclaration> tools)
    {
        var anthropicTools = new List<Dictionary<string, object?>>(tools.Count);
        foreach (var t in tools)
        {
            using var schemaDoc = JsonDocument.Parse(string.IsNullOrWhiteSpace(t.InputSchemaJson) ? """{"type":"object"}""" : t.InputSchemaJson);
            var anthropicTool = new Dictionary<string, object?>
            {
                ["name"] = t.Name,
                ["description"] = t.Description,
                ["input_schema"] = schemaDoc.RootElement.Clone(),
            };
            if (t.InputExamples is { Count: > 0 } examples)
                anthropicTool["input_examples"] = examples.Select(example => example.Clone()).ToList();
            anthropicTools.Add(anthropicTool);
        }
        return anthropicTools;
    }

    private ProviderCallbacks CreateAnthropicCallbacks(
        string name,
        string modelId,
        string? apiKey,
        Uri? endpoint,
        int maxTokens,
        string apiVersion)
    {
        async Task<HttpResponseMessage> SendAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, bool stream, CancellationToken ct)
        {
            if (endpoint is null && string.IsNullOrWhiteSpace(apiKey))
            {
                throw new AIException(
                    $"Provider '{name}' (anthropic, model '{modelId}') has no API key: set the apiKey option (for example from the ANTHROPIC_API_KEY environment variable), or configure an endpoint, IChatClient or callback.", AIErrorCodes.ProviderCredentialsMissing);
            }
            using var req = new HttpRequestMessage(HttpMethod.Post, AnthropicMessagesUrl(endpoint));
            if (!string.IsNullOrWhiteSpace(apiKey))
                req.Headers.TryAddWithoutValidation("x-api-key", apiKey);
            req.Headers.TryAddWithoutValidation("anthropic-version", apiVersion);

            var bodyObj = new Dictionary<string, object?>
            {
                ["model"] = modelId,
                ["max_tokens"] = EffectiveMaxOutputTokens() is { } cap ? Math.Min(maxTokens, cap) : maxTokens,
                ["messages"] = AnthropicWireMessages(messages),
            };
            if (stream)
                bodyObj["stream"] = true;
            var anthropicSystem = WithJsonReply(ModelCallScopes.Instructions, ModelCallScopes.OutputSchemaJson);
            if (!string.IsNullOrEmpty(anthropicSystem))
                bodyObj["system"] = anthropicSystem;

            if (tools is { Count: > 0 })
                bodyObj["tools"] = AnthropicWireTools(tools);

            var anthropicBody = MergeProviderOptions("anthropic", JsonSerializer.Serialize(bodyObj));
            ApplyReasoning(anthropicBody, "anthropic", modelId, IsReasoningBlocked(name));
            StrictOutputFor("anthropic", name);
            ApplyToolChoice(anthropicBody, "anthropic", tools is { Count: > 0 }, hasToolTurns: false, toolsKey: "tools");
            if (!TemperatureBlocked("anthropic", name, modelId) && ModelCallScopes.CallSettings?.Temperature is { } anthropicTemperature) anthropicBody["temperature"] = anthropicTemperature;
            ApplySampling(anthropicBody, "anthropic");
            req.Content = new StringContent(anthropicBody.ToJsonString(), Encoding.UTF8, "application/json");
            return await SendToProviderAsync(name, "anthropic", req, ct, stream ? HttpCompletionOption.ResponseHeadersRead : HttpCompletionOption.ResponseContentRead).ConfigureAwait(false);
        }

        return new ProviderCallbacks(
            async (messages, tools, ct) =>
            {
                using var res = await SendAsync(messages, tools, false, ct).ConfigureAwait(false);
                var body = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                if (!res.IsSuccessStatusCode)
                    throw ProviderWireNormalizer.CreateHttpException($"Anthropic provider '{name}'", (int)res.StatusCode, body, [apiKey], res.Headers.RetryAfter);
                return WithResponse("anthropic", UnfenceJson(ParseAnthropicResponse(body)), res);
            },
            (messages, tools, ct) => StreamAnswerAsync("anthropic", $"Anthropic provider '{name}'", [apiKey], false, streamCt => SendAsync(messages, tools, true, streamCt), json => UnfenceJson(ParseAnthropicResponse(json)), ct));
    }
}
