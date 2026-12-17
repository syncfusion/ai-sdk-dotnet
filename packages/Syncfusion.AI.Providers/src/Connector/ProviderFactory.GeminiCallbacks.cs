using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private static string GeminiGenerateUrl(Uri? endpoint, string modelId, bool stream)
    {
        var baseUrl = endpoint is not null
            ? endpoint.ToString().TrimEnd('/')
            : "https://generativelanguage.googleapis.com";
        var action = stream ? "streamGenerateContent" : "generateContent";
        var sse = stream ? "?alt=sse" : "";
        return baseUrl.Contains(":generateContent", StringComparison.OrdinalIgnoreCase) || baseUrl.Contains(":streamGenerateContent", StringComparison.OrdinalIgnoreCase)
            ? stream
                ? baseUrl.Replace(":generateContent", ":streamGenerateContent", StringComparison.OrdinalIgnoreCase) + (baseUrl.Contains("alt=sse", StringComparison.OrdinalIgnoreCase) ? "" : baseUrl.Contains('?', StringComparison.Ordinal) ? "&alt=sse" : "?alt=sse")
                : baseUrl
            : baseUrl.EndsWith("/v1beta", StringComparison.OrdinalIgnoreCase)
                ? $"{baseUrl}/models/{Uri.EscapeDataString(modelId)}:{action}{sse}"
                : $"{baseUrl}/v1beta/models/{Uri.EscapeDataString(modelId)}:{action}{sse}";
    }

    private static List<Dictionary<string, object?>> GeminiContents(IReadOnlyList<RunMessage> messages)
    {
        var contents = new List<Dictionary<string, object?>>(messages.Count);
        for (var i = 0; i < messages.Count; i++)
        {
            var m = messages[i];
            if (m.Role == RunMessageKind.Tool)
            {
                var fnName = m.ToolName ?? m.ToolCallId ?? "tool";
                var inputJson = string.IsNullOrWhiteSpace(m.ToolInputJson) ? "{}" : m.ToolInputJson;
                using var inputDoc = JsonDocument.Parse(inputJson);
                contents.Add(new Dictionary<string, object?>
                {
                    ["role"] = "model",
                    ["parts"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["functionCall"] = new Dictionary<string, object?>
                            {
                                ["name"] = fnName,
                                ["args"] = inputDoc.RootElement.Clone(),
                            },
                        },
                    },
                });
                contents.Add(new Dictionary<string, object?>
                {
                    ["role"] = "user",
                    ["parts"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["functionResponse"] = new Dictionary<string, object?>
                            {
                                ["name"] = fnName,
                                ["response"] = new Dictionary<string, object?> { ["result"] = m.Text ?? "" },
                            },
                        },
                    },
                });
            }
            else
            {
                contents.Add(new Dictionary<string, object?>
                {
                    ["role"] = m.Role == RunMessageKind.Assistant ? "model" : "user",
                    ["parts"] = new object[]
                    {
                        new Dictionary<string, object?> { ["text"] = m.Text ?? "" },
                    },
                });
            }
        }
        return contents;
    }

    private static object[] GeminiToolDeclarations(IReadOnlyList<ToolDeclaration> tools)
    {
        var declarations = new List<Dictionary<string, object?>>(tools.Count);
        foreach (var t in tools)
        {
            using var schemaDoc = JsonDocument.Parse(string.IsNullOrWhiteSpace(t.InputSchemaJson) ? """{"type":"object"}""" : t.InputSchemaJson);
            declarations.Add(new Dictionary<string, object?>
            {
                ["name"] = t.Name,
                ["description"] = ToolDescriptions.Describe(t),
                ["parameters"] = schemaDoc.RootElement.Clone(),
            });
        }
        return new object[]
        {
            new Dictionary<string, object?> { ["functionDeclarations"] = declarations },
        };
    }

    private static void ApplyGeminiJsonOutput(JsonObject geminiBody)
    {
        var generationConfig = geminiBody["generationConfig"] as JsonObject ?? new JsonObject();
        generationConfig.Remove("responseJsonSchema"); // would conflict with responseSchema; the output schema wins (step 3)
        generationConfig["responseMimeType"] = "application/json";
        if (!string.IsNullOrWhiteSpace(ModelCallScopes.OutputSchemaJson))
            generationConfig["responseSchema"] = JsonSerializer.SerializeToNode(ProviderGeminiSchemaSanitizer.SanitizeElement(JsonDocument.Parse(ModelCallScopes.OutputSchemaJson).RootElement));
        geminiBody["generationConfig"] = generationConfig;
    }

    private ProviderCallbacks CreateGeminiCallbacks(
        string name,
        string modelId,
        string? apiKey,
        Uri? endpoint)
    {
        async Task<HttpResponseMessage> SendAsync(IReadOnlyList<RunMessage> messages, IReadOnlyList<ToolDeclaration> tools, bool stream, CancellationToken ct)
        {
            if (endpoint is null && string.IsNullOrWhiteSpace(apiKey))
            {
                throw new AIException(
                    $"Provider '{name}' (gemini, model '{modelId}') has no API key: set the apiKey option (for example from the GEMINI_API_KEY environment variable), or configure an endpoint, IChatClient or callback.", AIErrorCodes.ProviderCredentialsMissing);
            }
            using var req = new HttpRequestMessage(HttpMethod.Post, GeminiGenerateUrl(endpoint, modelId, stream));
            if (!string.IsNullOrWhiteSpace(apiKey))
                req.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);

            var bodyObj = new Dictionary<string, object?>
            {
                ["contents"] = GeminiContents(messages),
            };

            if (!string.IsNullOrEmpty(ModelCallScopes.Instructions))
            {
                bodyObj["systemInstruction"] = new Dictionary<string, object?>
                {
                    ["parts"] = new object[] { new Dictionary<string, object?> { ["text"] = ModelCallScopes.Instructions } },
                };
            }

            if (tools is { Count: > 0 })
                bodyObj["tools"] = GeminiToolDeclarations(tools);

            var geminiBody = WithGroupedSettings(MergeProviderOptions("gemini", JsonSerializer.Serialize(bodyObj)), "generationConfig", "temperature", "maxOutputTokens", TemperatureBlocked("gemini", name, modelId));
            ApplyReasoning(geminiBody, "gemini", modelId, IsReasoningBlocked(name));
            StrictOutputFor("gemini", name);
            ApplyToolChoice(geminiBody, "gemini", tools is { Count: > 0 }, hasToolTurns: false, toolsKey: "tools");
            ApplySampling(geminiBody, "gemini");
            if (ModelCallScopes.IsJsonRequested)
                ApplyGeminiJsonOutput(geminiBody);
            req.Content = new StringContent(geminiBody.ToJsonString(), Encoding.UTF8, "application/json");
            return await SendToProviderAsync(name, "gemini", req, ct, stream ? HttpCompletionOption.ResponseHeadersRead : HttpCompletionOption.ResponseContentRead).ConfigureAwait(false);
        }

        return new ProviderCallbacks(
            async (messages, tools, ct) =>
            {
                using var res = await SendAsync(messages, tools, false, ct).ConfigureAwait(false);
                var body = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                if (!res.IsSuccessStatusCode)
                {
                    // Gemini answers a rejected key with HTTP 400 and "API key not valid"; report
                    // it as the auth failure it is.
                    var status = (int)res.StatusCode == 400 && body.Contains("API key not valid", StringComparison.OrdinalIgnoreCase) ? 401 : (int)res.StatusCode;
                    throw ProviderWireNormalizer.CreateHttpException($"Gemini provider '{name}'", status, body, [apiKey], res.Headers.RetryAfter);
                }
                return WithResponse("gemini", ParseGeminiResponse(body), res);
            },
            (messages, tools, ct) => StreamAnswerAsync("gemini", $"Gemini provider '{name}'", [apiKey], false, streamCt => SendAsync(messages, tools, true, streamCt), ParseGeminiResponse, ct));
    }
}
