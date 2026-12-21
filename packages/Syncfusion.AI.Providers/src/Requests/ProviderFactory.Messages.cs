using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private static List<Dictionary<string, object?>> ToWireMessages(IReadOnlyList<RunMessage> messages)
    {
        var list = new List<Dictionary<string, object?>>(messages.Count + 1);
        if (!string.IsNullOrEmpty(ModelCallScopes.Instructions))
            list.Add(new Dictionary<string, object?> { ["role"] = "system", ["content"] = ModelCallScopes.Instructions });
        for (var i = 0; i < messages.Count; i++)
        {
            var m = messages[i];
            if (m.Role == RunMessageKind.Tool)
            {
                var toolRunStart = i;
                while (i + 1 < messages.Count && messages[i + 1].Role == RunMessageKind.Tool)
                    i++;

                AddToolRun(list, messages, toolRunStart, i);
                continue;
            }

            var role = m.Role == RunMessageKind.Assistant ? "assistant" : "user";
            list.Add(new Dictionary<string, object?>
            {
                ["role"] = role,
                ["content"] = m.Text ?? "",
            });
        }
        return list;
    }

    private static void AddToolRun(List<Dictionary<string, object?>> list, IReadOnlyList<RunMessage> messages, int toolRunStart, int toolRunEnd)
    {
        var prev = list.Count > 0 ? list[^1] : null;
        var prevHasToolCalls = prev is not null
            && prev.TryGetValue("role", out var prevRole)
            && string.Equals(prevRole as string, "assistant", StringComparison.Ordinal)
            && prev.ContainsKey("tool_calls");

        if (!prevHasToolCalls)
        {
            var synthToolCalls = new List<Dictionary<string, object?>>(toolRunEnd - toolRunStart + 1);
            for (var j = toolRunStart; j <= toolRunEnd; j++)
            {
                var tm = messages[j];
                synthToolCalls.Add(new Dictionary<string, object?>
                {
                    ["id"] = tm.ToolCallId ?? $"call-{j + 1}",
                    ["type"] = "function",
                    ["function"] = new Dictionary<string, object?>
                    {
                        ["name"] = tm.ToolName ?? "tool",
                        ["arguments"] = string.IsNullOrWhiteSpace(tm.ToolInputJson) ? "{}" : tm.ToolInputJson,
                    },
                });
            }
            list.Add(new Dictionary<string, object?>
            {
                ["role"] = "assistant",
                ["content"] = null,
                ["tool_calls"] = synthToolCalls,
            });
        }

        for (var j = toolRunStart; j <= toolRunEnd; j++)
        {
            var tm = messages[j];
            var toolItem = new Dictionary<string, object?>
            {
                ["role"] = "tool",
                ["content"] = tm.Text ?? "",
                ["tool_call_id"] = !string.IsNullOrEmpty(tm.ToolCallId) ? tm.ToolCallId : $"call-{j + 1}",
            };
            list.Add(toolItem);
        }
    }

    private static List<Dictionary<string, object?>>? ToWireTools(IReadOnlyList<ToolDeclaration> tools)
    {
        if (tools is null || tools.Count == 0)
            return null;
        var list = new List<Dictionary<string, object?>>(tools.Count);
        foreach (var t in tools)
        {
            using var schemaDoc = JsonDocument.Parse(string.IsNullOrWhiteSpace(t.InputSchemaJson) ? """{"type":"object"}""" : t.InputSchemaJson);
            list.Add(new Dictionary<string, object?>
            {
                ["type"] = "function",
                ["function"] = new Dictionary<string, object?>
                {
                    ["name"] = t.Name,
                    ["description"] = ToolDescriptions.Describe(t),
                    ["parameters"] = schemaDoc.RootElement.Clone(),
                },
            });
        }
        return list;
    }

    /// <summary>
    /// True when the provider's descriptor says explicitly that it has no reasoning mode (RG-10
    /// D2). Unknown (<c>null</c>) sends the settings.
    /// </summary>
    /// <summary>
    /// <c>true</c> when the run asked for strict output and the provider supports it; otherwise
    /// warns <c>strict_output_unsupported</c> (only when a schema is set).
    /// </summary>
    private bool StrictOutputFor(string kind, string name)
    {
        if (!ModelCallScopes.IsStrictOutput || string.IsNullOrWhiteSpace(ModelCallScopes.OutputSchemaJson)) return false;
        var supported = Providers.TryGetValue(name, out var record) && record.Capabilities?.CanStrictOutput is { } declared
            ? declared
            : kind is "openai" or "azure";
        if (!supported) ModelCallScopes.AddWarning("strict_output_unsupported");
        return supported;
    }

    /// <summary>
    /// Step 2 of the request order: merges <c>ProviderOptions[kind]</c> into the base body. Typed
    /// fragments are applied after it (RG-05 D3).
    /// </summary>
    private static JsonObject MergeProviderOptions(string kind, string baseJson)
    {
        var body = (JsonObject)JsonNode.Parse(baseJson)!;
        ProviderOptionKeys.Reserved.TryGetValue(kind, out var reserved);
        ProviderOptionKeys.Aliases.TryGetValue(kind, out var aliases);
        return ProviderOptionsMerger.Merge(kind, body, ModelCallScopes.CallSettings?.ProviderOptions, reserved ?? Array.Empty<string>(), aliases);
    }

    private static string BuildOpenAIChatPayload(
        string kind,
        string modelId,
        IReadOnlyList<RunMessage> messages,
        IReadOnlyList<ToolDeclaration> tools,
        bool includeModel,
        string? outputSchemaJson = null,
        double? temperature = null,
        int? seed = null,
        bool stream = false,
        bool isReasoningBlocked = false,
        bool strict = false,
        bool temperatureBlocked = false)
    {
        var bodyObj = new Dictionary<string, object?>
        {
            ["messages"] = ToWireMessages(messages),
        };
        if (includeModel)
            bodyObj["model"] = modelId;
        var wireTools = ToWireTools(tools);
        if (wireTools is not null)
            bodyObj["tools"] = wireTools;
        if (!temperatureBlocked && (ModelCallScopes.CallSettings?.Temperature ?? temperature) is { } effectiveTemperature)
            bodyObj["temperature"] = effectiveTemperature;
        if (EffectiveMaxOutputTokens() is { } maxOutputTokens)
            bodyObj["max_completion_tokens"] = maxOutputTokens;
        if (seed.HasValue)
            bodyObj["seed"] = seed.Value;
        if (stream)
        {
            bodyObj["stream"] = true;
            bodyObj["stream_options"] = new Dictionary<string, object?> { ["include_usage"] = true };
        }
        var merged = MergeProviderOptions(kind, JsonSerializer.Serialize(bodyObj));
        ApplyReasoning(merged, kind, modelId, isReasoningBlocked);
        ApplyToolChoice(merged, "openai", wireTools is not null, hasToolTurns: false, toolsKey: "tools");
        ApplySampling(merged, kind);
        if (!string.IsNullOrWhiteSpace(outputSchemaJson))
        {
            var jsonSchema = new JsonObject { ["name"] = ModelCallScopes.OutputName ?? "structured_output" };
            if (ModelCallScopes.OutputDescription is { } description) jsonSchema["description"] = description;
            var schemaNode = JsonNode.Parse(outputSchemaJson)!;
            if (strict)
            {
                jsonSchema["strict"] = true;
                schemaNode = StrictOutputSchema.ToStrict(schemaNode);
            }
            jsonSchema["schema"] = schemaNode;
            merged["response_format"] = new JsonObject { ["type"] = "json_schema", ["json_schema"] = jsonSchema };
        }
        else if (ModelCallScopes.IsJsonOutput)
        {
            merged["response_format"] = new JsonObject { ["type"] = "json_object" };
        }
        return merged.ToJsonString();
    }
}
