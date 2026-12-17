using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private static string StringOr(JsonElement element, string name, string fallback) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : fallback;

    private static string ArgumentsJsonOf(JsonElement element, string name) =>
        element.TryGetProperty(name, out var args)
            ? (args.ValueKind == JsonValueKind.String ? args.GetString() ?? "{}" : args.GetRawText())
            : "{}";

    private static int Int32Or0(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : 0;

    private static void AppendText(StringBuilder builder, JsonElement element)
    {
        if (element.TryGetProperty("text", out var txtEl) && txtEl.ValueKind == JsonValueKind.String)
            builder.Append(txtEl.GetString());
    }

    private static ToolCall NativeToolCall(JsonElement block, string idName, string idPrefix, int index, string argumentsName) =>
        new(StringOr(block, idName, $"{idPrefix}{index}"), StringOr(block, "name", "tool"), ArgumentsJsonOf(block, argumentsName));

    internal static ModelTurn ParseAnthropicResponse(string responseJson)
    {
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(responseJson) ? "{}" : responseJson);
        var root = doc.RootElement;
        var textBuilder = new StringBuilder();
        List<ToolCall>? toolCalls = null;

        if (root.TryGetProperty("content", out var contentArr) && contentArr.ValueKind == JsonValueKind.Array)
        {
            var idx = 0;
            foreach (var block in contentArr.EnumerateArray())
            {
                var type = block.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String
                    ? tEl.GetString()
                    : null;
                if (type == "text")
                {
                    AppendText(textBuilder, block);
                }
                else if (type == "tool_use")
                {
                    idx++;
                    (toolCalls ??= []).Add(NativeToolCall(block, "id", "toolu_", idx, "input"));
                }
            }
        }

        ModelTokenCounts? tokenCounts = null;
        if (root.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
        {
            var read = IntOf(usage, "cache_read_input_tokens");
            var write = IntOf(usage, "cache_creation_input_tokens");
            tokenCounts = new ModelTokenCounts(Int32Or0(usage, "input_tokens") + (read ?? 0) + (write ?? 0), Int32Or0(usage, "output_tokens"), read, write);
        }

        var (anthropicFinish, anthropicRaw) = FinishFields(StringProperty(root, "stop_reason"));
        return new ModelTurn(toolCalls, textBuilder.ToString(), tokenCounts, FinishReason: anthropicFinish, RawFinishReason: anthropicRaw,
            ProviderMetadata: ProviderMetadataFor("anthropic", root.TryGetProperty("usage", out var rawUsage) ? rawUsage : null, StringProperty(root, "stop_reason"), StringProperty(root, "id")));
    }

    internal static ModelTurn ParseGeminiResponse(string responseJson)
    {
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(responseJson) ? "{}" : responseJson);
        var root = doc.RootElement;
        var textBuilder = new StringBuilder();
        List<ToolCall>? toolCalls = null;

        if (TryGetGeminiParts(root, out var parts))
        {
            var idx = 0;
            foreach (var part in parts.EnumerateArray())
            {
                AppendText(textBuilder, part);
                if (part.TryGetProperty("functionCall", out var fcEl) && fcEl.ValueKind == JsonValueKind.Object)
                {
                    idx++;
                    (toolCalls ??= []).Add(NativeToolCall(fcEl, "id", "gemini-call-", idx, "args"));
                }
            }
        }

        ModelTokenCounts? tokenCounts = null;
        if (root.TryGetProperty("usageMetadata", out var usage) && usage.ValueKind == JsonValueKind.Object)
        {
            var thoughts = IntOf(usage, "thoughtsTokenCount");
            tokenCounts = new ModelTokenCounts(Int32Or0(usage, "promptTokenCount"), Int32Or0(usage, "candidatesTokenCount") + (thoughts ?? 0), IntOf(usage, "cachedContentTokenCount"), ReasoningOutput: thoughts);
        }

        string? geminiFinish = root.TryGetProperty("candidates", out var cands) && cands.ValueKind == JsonValueKind.Array && cands.GetArrayLength() > 0
            ? StringProperty(cands[0], "finishReason")
            : null;
        var (geminiNormalized, geminiRaw) = FinishFields(geminiFinish, toolCalls is not null);
        return new ModelTurn(toolCalls, textBuilder.ToString(), tokenCounts, FinishReason: geminiNormalized, RawFinishReason: geminiRaw,
            ProviderMetadata: ProviderMetadataFor("gemini", root.TryGetProperty("usageMetadata", out var rawUsage) ? rawUsage : null, geminiFinish, StringProperty(root, "responseId")));
    }

    private static bool TryGetGeminiParts(JsonElement root, out JsonElement parts)
    {
        parts = default;
        if (!(root.TryGetProperty("candidates", out var candidates) && candidates.ValueKind == JsonValueKind.Array && candidates.GetArrayLength() > 0))
            return false;
        return candidates[0].TryGetProperty("content", out var content) &&
            content.ValueKind == JsonValueKind.Object &&
            content.TryGetProperty("parts", out parts) &&
            parts.ValueKind == JsonValueKind.Array;
    }

    internal static ModelTurn ParseBedrockResponse(string responseJson)
    {
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(responseJson) ? "{}" : responseJson);
        var root = doc.RootElement;
        var textBuilder = new StringBuilder();
        List<ToolCall>? toolCalls = null;

        if (TryGetBedrockContent(root, out var contentArr))
        {
            var idx = 0;
            foreach (var block in contentArr.EnumerateArray())
            {
                AppendText(textBuilder, block);
                if (block.TryGetProperty("toolUse", out var tuEl) && tuEl.ValueKind == JsonValueKind.Object)
                {
                    idx++;
                    (toolCalls ??= []).Add(NativeToolCall(tuEl, "toolUseId", "tooluse-", idx, "input"));
                }
            }
        }

        ModelTokenCounts? tokenCounts = null;
        if (root.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
        {
            var read = IntOf(usage, "cacheReadInputTokens");
            var write = IntOf(usage, "cacheWriteInputTokens");
            tokenCounts = new ModelTokenCounts(Int32Or0(usage, "inputTokens") + (read ?? 0) + (write ?? 0), Int32Or0(usage, "outputTokens"), read, write);
        }

        var (bedrockFinish, bedrockRaw) = FinishFields(StringProperty(root, "stopReason"));
        return new ModelTurn(toolCalls, textBuilder.ToString(), tokenCounts, FinishReason: bedrockFinish, RawFinishReason: bedrockRaw,
            ProviderMetadata: ProviderMetadataFor("bedrock", root.TryGetProperty("usage", out var rawUsage) ? rawUsage : null, StringProperty(root, "stopReason"), null));
    }

    private static bool TryGetBedrockContent(JsonElement root, out JsonElement contentArr)
    {
        contentArr = default;
        return root.TryGetProperty("output", out var outputEl) &&
            outputEl.ValueKind == JsonValueKind.Object &&
            outputEl.TryGetProperty("message", out var msgEl) &&
            msgEl.ValueKind == JsonValueKind.Object &&
            msgEl.TryGetProperty("content", out contentArr) &&
            contentArr.ValueKind == JsonValueKind.Array;
    }
}
