using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private static string BedrockConverseUrl(Uri? endpoint, string effectiveRegion, string modelId, bool stream)
    {
        var baseUrl = endpoint is not null
            ? endpoint.ToString().TrimEnd('/')
            : $"https://bedrock-runtime.{effectiveRegion}.amazonaws.com";
        return baseUrl.EndsWith("/converse", StringComparison.OrdinalIgnoreCase) || baseUrl.EndsWith("/converse-stream", StringComparison.OrdinalIgnoreCase)
            ? stream
                ? Regex.Replace(baseUrl, "/converse$", "/converse-stream", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                : Regex.Replace(baseUrl, "/converse-stream$", "/converse", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            : $"{baseUrl}/model/{Uri.EscapeDataString(modelId)}/{(stream ? "converse-stream" : "converse")}";
    }

    private static List<Dictionary<string, object?>> BedrockWireMessages(IReadOnlyList<RunMessage> messages)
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
                            ["toolUse"] = new Dictionary<string, object?>
                            {
                                ["toolUseId"] = toolUseId,
                                ["name"] = m.ToolName ?? "tool",
                                ["input"] = inputDoc.RootElement.Clone(),
                            },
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
                            ["toolResult"] = new Dictionary<string, object?>
                            {
                                ["toolUseId"] = toolUseId,
                                ["content"] = new object[]
                                {
                                    new Dictionary<string, object?> { ["text"] = m.Text ?? "" },
                                },
                            },
                        },
                    },
                });
            }
            else
            {
                wireMessages.Add(new Dictionary<string, object?>
                {
                    ["role"] = m.Role == RunMessageKind.Assistant ? "assistant" : "user",
                    ["content"] = new object[]
                    {
                        new Dictionary<string, object?> { ["text"] = m.Text ?? "" },
                    },
                });
            }
        }
        return wireMessages;
    }

    private static Dictionary<string, object?> BedrockToolConfig(IReadOnlyList<ToolDeclaration> tools)
    {
        var toolSpecs = new List<Dictionary<string, object?>>(tools.Count);
        foreach (var t in tools)
        {
            using var schemaDoc = JsonDocument.Parse(string.IsNullOrWhiteSpace(t.InputSchemaJson) ? """{"type":"object"}""" : t.InputSchemaJson);
            toolSpecs.Add(new Dictionary<string, object?>
            {
                ["toolSpec"] = new Dictionary<string, object?>
                {
                    ["name"] = t.Name,
                    ["description"] = ToolDescriptions.Describe(t),
                    ["inputSchema"] = new Dictionary<string, object?>
                    {
                        ["json"] = schemaDoc.RootElement.Clone(),
                    },
                },
            });
        }
        return new Dictionary<string, object?>
        {
            ["tools"] = toolSpecs,
        };
    }

    private ProviderCallbacks CreateBedrockCallbacks(
        string name,
        string modelId,
        string region,
        string? apiKey,
        string? accessKeyId,
        string? secretAccessKey,
        string? sessionToken,
        Uri? endpoint)
    {
        async Task<HttpResponseMessage> SendAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, bool stream, CancellationToken ct)
        {
            var hasBearer = !string.IsNullOrWhiteSpace(apiKey);
            var hasSigV4 = !string.IsNullOrWhiteSpace(accessKeyId) && !string.IsNullOrWhiteSpace(secretAccessKey);
            if (endpoint is null && !hasBearer && !hasSigV4)
            {
                throw new AIException(
                    $"Provider '{name}' (bedrock, model '{modelId}') has no credentials: set the apiKey option (for example from the AWS_BEARER_TOKEN_BEDROCK environment variable) or accessKeyId and secretAccessKey, or configure an endpoint, IChatClient or callback.", AIErrorCodes.ProviderCredentialsMissing);
            }

            var effectiveRegion = string.IsNullOrWhiteSpace(region) ? "us-east-1" : region;
            var url = BedrockConverseUrl(endpoint, effectiveRegion, modelId, stream);

            var bodyObj = new Dictionary<string, object?>
            {
                ["messages"] = BedrockWireMessages(messages),
            };

            var bedrockSystem = WithJsonReply(ModelCallScopes.Instructions, ModelCallScopes.OutputSchemaJson);
            if (!string.IsNullOrEmpty(bedrockSystem))
                bodyObj["system"] = new object[] { new Dictionary<string, object?> { ["text"] = bedrockSystem } };

            if (tools is { Count: > 0 })
                bodyObj["toolConfig"] = BedrockToolConfig(tools);

            var bedrockBody = WithGroupedSettings(MergeProviderOptions("bedrock", JsonSerializer.Serialize(bodyObj)), "inferenceConfig", "temperature", "maxTokens", TemperatureBlocked("bedrock", name, modelId));
            ApplyReasoning(bedrockBody, "bedrock", modelId, IsReasoningBlocked(name));
            StrictOutputFor("bedrock", name);
            // Converse rejects tool turns in the history without toolConfig, so a "none" with such
            // a history keeps the tools and Core enforces it.
            ApplyToolChoice(bedrockBody, "bedrock", tools is { Count: > 0 }, hasToolTurns: messages.Any(m => m.Role == RunMessageKind.Tool), toolsKey: "toolConfig");
            ApplySampling(bedrockBody, "bedrock");
            var payloadJson = bedrockBody.ToJsonString();
            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            if (hasBearer)
            {
                req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {apiKey}");
            }
            else if (hasSigV4)
            {
                SignBedrockRequestSigV4(req, new Uri(url), effectiveRegion, accessKeyId!, secretAccessKey!, sessionToken, payloadJson);
            }

            req.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");
            return await SendToProviderAsync(name, "bedrock", req, ct, stream ? HttpCompletionOption.ResponseHeadersRead : HttpCompletionOption.ResponseContentRead).ConfigureAwait(false);
        }

        return new ProviderCallbacks(
            async (messages, tools, ct) =>
            {
                using var res = await SendAsync(messages, tools, false, ct).ConfigureAwait(false);
                var body = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                if (!res.IsSuccessStatusCode)
                    throw ProviderWireNormalizer.CreateHttpException($"Bedrock provider '{name}'", (int)res.StatusCode, body, [apiKey, secretAccessKey, sessionToken], res.Headers.RetryAfter);
                return WithResponse("bedrock", UnfenceJson(ParseBedrockResponse(body)), res);
            },
            (messages, tools, ct) => StreamAnswerAsync("bedrock", $"Bedrock provider '{name}'", [apiKey, secretAccessKey, sessionToken], false, streamCt => SendAsync(messages, tools, true, streamCt), json => UnfenceJson(ParseBedrockResponse(json)), ct));
    }
}
