using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private static readonly Regex OllamaThinkRegex = new(@"^\s*<think>([\s\S]*?)</think>\s*", RegexOptions.CultureInvariant);
    private static bool IsContentFilterHttpError(int statusCode, string? responseBody)
    {
        if (statusCode != 400 || string.IsNullOrWhiteSpace(responseBody))
            return false;
        return responseBody.Contains("content_filter", StringComparison.OrdinalIgnoreCase)
            || responseBody.Contains("ResponsibleAIPolicyViolation", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Adds the provider's response id, model and headers (credential headers removed) to a turn as
    /// <see cref="ModelTurn.Response"/>.
    /// </summary>
    private static ModelTurn WithResponse(string kind, ModelTurn turn, HttpResponseMessage res)
    {
        var headers = ModelResponseMetadata.FilterHeaders(res.Headers.Concat(res.Content.Headers).Select(h => KeyValuePair.Create(h.Key, string.Join(", ", h.Value))));
        var id = turn.ProviderMetadata is { } meta && meta.TryGetValue(kind, out var obj) && obj["id"] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
        return turn with { Response = new ModelResponseMetadata(id, turn.ResolvedModel, null, headers.Count > 0 ? headers : null) };
    }

    /// <summary>
    /// What a response gives back that the typed result has no field for (RG-05 D6): raw usage,
    /// native finish reason, identifiers.
    /// </summary>
    private static IReadOnlyDictionary<string, JsonObject>? ProviderMetadataFor(string kind, JsonElement? usage, string? finishReason, string? id, string? systemFingerprint = null)
    {
        var meta = new JsonObject();
        if (usage is { ValueKind: JsonValueKind.Object } u) meta["usage"] = JsonNode.Parse(u.GetRawText());
        if (!string.IsNullOrEmpty(finishReason)) meta["finishReason"] = finishReason;
        if (!string.IsNullOrEmpty(id)) meta["id"] = id;
        if (!string.IsNullOrEmpty(systemFingerprint)) meta["system_fingerprint"] = systemFingerprint;
        return meta.Count == 0 ? null : new Dictionary<string, JsonObject> { [kind] = meta };
    }

    private static string? StringProperty(JsonElement root, string name) =>
        root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String ? el.GetString() : null;

    internal static ModelTurn ParseChatCompletionsResponse(string responseJson) => ParseChatCompletionsResponse(responseJson, "openai");

    internal static ModelTurn ParseChatCompletionsResponse(string responseJson, string kind)
    {
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(responseJson) ? "{}" : responseJson);
        var root = doc.RootElement;
        var hasMsg = TryFindChatMessage(root, out var msgEl, out var finishReason);

        string? refusal = null;
        if (hasMsg && msgEl.TryGetProperty("refusal", out var refEl) && refEl.ValueKind == JsonValueKind.String)
            refusal = refEl.GetString();

        finishReason ??= StringProperty(root, "done_reason");
        var (normalizedFinishReason, _) = ProviderWireNormalizer.NormalizeFinishReason(finishReason);
        var (finishField, rawFinishField) = FinishFields(finishReason);
        RunFailureKind? failReason = null;
        if (normalizedFinishReason == "content_filter" || !string.IsNullOrEmpty(refusal))
            failReason = RunFailureKind.PolicyBlocked;

        var text = ChatCompletionsText(root, hasMsg, msgEl, refusal);
        var thinkReasoning = TakeOllamaThink(kind, ref text);
        var toolCalls = hasMsg ? ChatCompletionsToolCalls(msgEl) : null;
        var tokenCounts = ChatCompletionsTokenCounts(root);
        var systemFingerprint = StringProperty(root, "system_fingerprint");
        var resolvedModel = StringProperty(root, "model");

        return new ModelTurn(
            toolCalls,
            text ?? "",
            tokenCounts,
            Reasoning: thinkReasoning,
            FailureReason: failReason,
            SystemFingerprint: systemFingerprint,
            ResolvedModel: resolvedModel,
            FinishReason: finishField,
            RawFinishReason: rawFinishField,
            ProviderMetadata: ProviderMetadataFor(
                kind,
                ChatCompletionsUsageForMetadata(root, kind),
                finishReason,
                StringProperty(root, "id"),
                systemFingerprint));
    }

    private static bool TryFindChatMessage(JsonElement root, out JsonElement msgEl, out string? finishReason)
    {
        msgEl = default;
        finishReason = null;
        if (root.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0)
        {
            var first = choices[0];
            if (first.TryGetProperty("finish_reason", out var frEl) && frEl.ValueKind == JsonValueKind.String)
                finishReason = frEl.GetString();
            return first.TryGetProperty("message", out msgEl);
        }
        return root.TryGetProperty("message", out msgEl) && msgEl.ValueKind == JsonValueKind.Object;
    }

    private static string? ChatCompletionsText(JsonElement root, bool hasMsg, JsonElement msgEl, string? refusal)
    {
        if (hasMsg && msgEl.TryGetProperty("content", out var contentEl) && contentEl.ValueKind == JsonValueKind.String)
            return contentEl.GetString();
        if (root.TryGetProperty("response", out var respEl) && respEl.ValueKind == JsonValueKind.String)
            return respEl.GetString();
        return string.IsNullOrEmpty(refusal) ? null : refusal;
    }

    // Ollama models put their reasoning in a leading <think> block of the text.
    private static string? TakeOllamaThink(string kind, ref string? text)
    {
        if (kind != "ollama" || text is null) return null;
        var think = OllamaThinkRegex.Match(text);
        if (!think.Success) return null;
        var reasoning = think.Groups[1].Value.Trim().Length > 0 ? think.Groups[1].Value.Trim() : null;
        text = text[think.Length..];
        return reasoning;
    }

    private static List<ToolCall>? ChatCompletionsToolCalls(JsonElement msgEl)
    {
        if (!(msgEl.TryGetProperty("tool_calls", out var tcArray) && tcArray.ValueKind == JsonValueKind.Array && tcArray.GetArrayLength() > 0))
            return null;
        var toolCalls = new List<ToolCall>();
        var idx = 0;
        foreach (var tc in tcArray.EnumerateArray())
        {
            idx++;
            var id = tc.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String
                ? idEl.GetString()!
                : $"call-{idx}";
            var fn = tc.TryGetProperty("function", out var fnEl) ? fnEl : tc;
            var name = fn.GetProperty("name").GetString()!;
            var argsJson = "{}";
            if (fn.TryGetProperty("arguments", out var argsEl))
            {
                argsJson = argsEl.ValueKind == JsonValueKind.String
                    ? argsEl.GetString() ?? "{}"
                    : argsEl.GetRawText();
            }
            toolCalls.Add(new ToolCall(id, name, argsJson));
        }
        return toolCalls;
    }

    private static ModelTokenCounts? ChatCompletionsTokenCounts(JsonElement root)
    {
        if (root.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
        {
            var input = usage.TryGetProperty("prompt_tokens", out var pt) && pt.ValueKind == JsonValueKind.Number ? pt.GetInt32() : 0;
            var output = usage.TryGetProperty("completion_tokens", out var ctEl) && ctEl.ValueKind == JsonValueKind.Number ? ctEl.GetInt32() : 0;
            return new ModelTokenCounts(
                input,
                output,
                usage.TryGetProperty("prompt_tokens_details", out var ptd) ? IntOf(ptd, "cached_tokens") : null,
                ReasoningOutput: usage.TryGetProperty("completion_tokens_details", out var ctd) ? IntOf(ctd, "reasoning_tokens") : null);
        }
        if (root.TryGetProperty("prompt_eval_count", out var pec) || root.TryGetProperty("eval_count", out _))
        {
            var input = pec.ValueKind == JsonValueKind.Number ? pec.GetInt32() : 0;
            var output = root.TryGetProperty("eval_count", out var ec) && ec.ValueKind == JsonValueKind.Number ? ec.GetInt32() : 0;
            return new ModelTokenCounts(input, output, IntOf(root, "prompt_eval_cached_count"));
        }
        return null;
    }

    private static JsonElement? ChatCompletionsUsageForMetadata(JsonElement root, string kind)
    {
        if (kind == "ollama" && root.TryGetProperty("eval_count", out var evalCount) && !root.TryGetProperty("usage", out _))
            return JsonDocument.Parse($"{{\"prompt_eval_count\":{(root.TryGetProperty("prompt_eval_count", out var pe) && pe.ValueKind == JsonValueKind.Number ? pe.GetInt32() : 0)},\"eval_count\":{(evalCount.ValueKind == JsonValueKind.Number ? evalCount.GetInt32() : 0)}}}").RootElement;
        return root.TryGetProperty("usage", out var rawUsage) ? rawUsage : null;
    }

    private static string? WithJsonReply(string? instructions, string? outputSchemaJson)
    {
        string? reply = null;
        if (!string.IsNullOrWhiteSpace(outputSchemaJson))
        {
            var about = ModelCallScopes.OutputDescription is { } d ? $". {d}" : "";
            reply = $"Reply with only a JSON object, with no code fence, that matches this JSON schema: {outputSchemaJson}{about}";
        }
        else if (ModelCallScopes.IsJsonOutput)
            reply = "Reply with only valid JSON, with no code fence.";
        return reply is null ? instructions : string.Join("\n\n", new[] { instructions, reply }.Where(p => !string.IsNullOrEmpty(p)));
    }

    /// <summary>
    /// Claude and the other Bedrock models have no JSON mode: they may wrap the JSON in a ```json
    /// fence, so the fence is removed.
    /// </summary>
    private static ModelTurn UnfenceJson(ModelTurn turn)
    {
        if (!ModelCallScopes.IsJsonRequested || turn.Text is null) return turn;
        var match = System.Text.RegularExpressions.Regex.Match(turn.Text, @"^\s*```(?:json)?\s*(.*?)\s*```\s*$", System.Text.RegularExpressions.RegexOptions.Singleline);
        return match.Success ? turn with { Text = match.Groups[1].Value } : turn;
    }
}
