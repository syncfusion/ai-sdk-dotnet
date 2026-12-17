using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Providers;

internal static partial class ProviderStream
{
    private static JsonObject Parse(string text, IStreamFailures fail, string what)
    {
        try
        {
            return JsonNode.Parse(text) as JsonObject ?? throw fail.Malformed($"{what} is not a JSON object");
        }
        catch (JsonException)
        {
            throw fail.Malformed($"{what} is not valid JSON");
        }
    }

    private static string? Str(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
    private static int? Int(JsonNode? node) => node is JsonValue v && v.TryGetValue<int>(out var n) ? n : null;
    private static JsonNode? Prop(JsonNode? node, string name) => node is JsonObject o && o.TryGetPropertyValue(name, out var v) ? v : null;

    private static int StatusOf(JsonNode? error, string? status = null)
    {
        var code = Prop(error, "code");
        return StatusOfStreamError(Str(Prop(error, "type")), Str(code), Int(code), status ?? Str(Prop(error, "status")), Str(Prop(error, "message")));
    }

    private static void ReadOpenAiEvent(Assembler asm, IStreamFailures fail, SseEvent e)
    {
        if (e.Data == "[DONE]" || e.Data.Trim().Length == 0) return;
        var chunk = Parse(e.Data, fail, "a streamed chunk");
        if (chunk["error"] is { } error) throw fail.ProviderError(StatusOf(error), new JsonObject { ["error"] = error.DeepClone() }.ToJsonString());
        if (Str(chunk["model"]) is { Length: > 0 } model) asm.Turn.Model = model;
        if (Str(chunk["system_fingerprint"]) is { Length: > 0 } fp) asm.Turn.SystemFingerprint = fp;
        var choice = chunk["choices"] is JsonArray { Count: > 0 } choices ? choices[0] : null;
        var delta = Prop(choice, "delta");
        asm.Reasoning(Str(Prop(delta, "reasoning_content")) ?? Str(Prop(delta, "reasoning")));
        asm.Text(Str(Prop(delta, "content")));
        if (Str(Prop(delta, "refusal")) is { Length: > 0 } refusal) asm.Turn.Refusal = (asm.Turn.Refusal ?? "") + refusal;
        if (Prop(delta, "tool_calls") is JsonArray calls)
        {
            foreach (var call in calls)
            {
                var fn = Prop(call, "function");
                asm.Fragment(Int(Prop(call, "index")) ?? 0, Str(Prop(call, "id")), Str(Prop(fn, "name")), Str(Prop(fn, "arguments")));
            }
        }
        if (Str(Prop(choice, "finish_reason")) is { Length: > 0 } finish) asm.Turn.FinishReason = finish;
        if (chunk["usage"] is JsonObject usage)
            asm.Usage(Int(usage["prompt_tokens"]), Int(usage["completion_tokens"]), Int(Prop(usage["prompt_tokens_details"], "cached_tokens")), reasoning: Int(Prop(usage["completion_tokens_details"], "reasoning_tokens")));
    }

    private static void ReadAnthropicEvent(Assembler asm, IStreamFailures fail, SseEvent e)
    {
        if (e.Data.Trim().Length == 0) return;
        var ev = Parse(e.Data, fail, "a streamed event");
        var type = Str(ev["type"]);
        if (type == "error" || e.Event == "error")
        {
            var error = ev["error"];
            throw fail.ProviderError(StatusOfStreamError(Str(Prop(error, "type")), message: Str(Prop(error, "message"))), new JsonObject { ["error"] = error?.DeepClone() }.ToJsonString());
        }
        var index = Int(ev["index"]) ?? 0;
        var delta = ev["delta"];
        switch (type)
        {
            case "message_start":
                if (Str(Prop(ev["message"], "model")) is { Length: > 0 } model) asm.Turn.Model = model;
                asm.AnthropicUsage(Prop(ev["message"], "usage"));
                break;
            case "content_block_start" when Str(Prop(ev["content_block"], "type")) == "tool_use":
                asm.Fragment(index, Str(Prop(ev["content_block"], "id")), Str(Prop(ev["content_block"], "name")));
                break;
            case "content_block_delta":
                var deltaType = Str(Prop(delta, "type"));
                if (deltaType == "text_delta") asm.Text(Str(Prop(delta, "text")));
                else if (deltaType == "thinking_delta") asm.Reasoning(Str(Prop(delta, "thinking")));
                else if (deltaType == "input_json_delta") asm.Fragment(index, args: Str(Prop(delta, "partial_json")));
                break;
            case "message_delta":
                if (Str(Prop(delta, "stop_reason")) is { Length: > 0 } stop) asm.Turn.FinishReason = stop;
                asm.AnthropicUsage(ev["usage"]);
                break;
        }
    }

    private static void ReadGeminiEvent(Assembler asm, IStreamFailures fail, SseEvent e)
    {
        if (e.Data.Trim().Length == 0) return;
        var chunk = Parse(e.Data, fail, "a streamed chunk");
        if (chunk["error"] is { } error) throw fail.ProviderError(StatusOf(error), new JsonObject { ["error"] = error.DeepClone() }.ToJsonString());
        if (Str(chunk["modelVersion"]) is { Length: > 0 } model) asm.Turn.Model = model;
        var candidate = chunk["candidates"] is JsonArray { Count: > 0 } candidates ? candidates[0] : null;
        if (Prop(Prop(candidate, "content"), "parts") is JsonArray parts)
            ReadGeminiParts(asm, parts);
        if (Str(Prop(candidate, "finishReason")) is { Length: > 0 } finish) asm.Turn.FinishReason = finish;
        if (chunk["usageMetadata"] is JsonObject usage)
            ReadGeminiUsage(asm, usage);
    }

    private static void ReadGeminiParts(Assembler asm, JsonArray parts)
    {
        foreach (var part in parts)
        {
            if (Prop(part, "functionCall") is JsonObject fc)
                asm.Whole("gemini-call-", Str(fc["id"]), Str(fc["name"]), fc["args"]?.ToJsonString() ?? "{}");
            else if (Prop(part, "thought") is JsonValue t && t.TryGetValue<bool>(out var thought) && thought)
                asm.Reasoning(Str(Prop(part, "text")));
            else
                asm.Text(Str(Prop(part, "text")));
        }
    }

    private static void ReadGeminiUsage(Assembler asm, JsonObject usage)
    {
        var candidateTokens = Int(usage["candidatesTokenCount"]);
        var thoughts = Int(usage["thoughtsTokenCount"]);
        asm.Usage(Int(usage["promptTokenCount"]), candidateTokens is null && thoughts is null ? null : (candidateTokens ?? 0) + (thoughts ?? 0), Int(usage["cachedContentTokenCount"]), reasoning: thoughts);
    }

    private static void ReadOllamaLine(Assembler asm, IStreamFailures fail, string line)
    {
        var l = Parse(line, fail, "a streamed line");
        if (Str(l["error"]) is { } error) throw fail.ProviderError(StatusOfStreamError(message: error), new JsonObject { ["error"] = error }.ToJsonString());
        if (Str(l["model"]) is { Length: > 0 } model) asm.Turn.Model = model;
        var message = l["message"];
        asm.Reasoning(Str(Prop(message, "thinking")));
        asm.Text(Str(Prop(message, "content")));
        if (Prop(message, "tool_calls") is JsonArray calls)
        {
            foreach (var call in calls)
            {
                var fn = Prop(call, "function");
                asm.Whole("call-", null, Str(Prop(fn, "name")), Prop(fn, "arguments")?.ToJsonString() ?? "{}");
            }
        }
        if (l["done"] is JsonValue d && d.TryGetValue<bool>(out var done) && done)
        {
            if (Str(l["done_reason"]) is { Length: > 0 } reason) asm.Turn.FinishReason = reason;
            asm.Usage(Int(l["prompt_eval_count"]), Int(l["eval_count"]), Int(l["prompt_eval_cached_count"]));
        }
    }

    private static void ReadBedrockFrame(Assembler asm, IStreamFailures fail, EventStreamFrame frame)
    {
        var body = Encoding.UTF8.GetString(frame.Payload);
        frame.Headers.TryGetValue(":message-type", out var kind);
        if (kind is "exception" or "error")
            throw BedrockStreamException(frame, fail, body);
        frame.Headers.TryGetValue(":event-type", out var name);
        var e = body.Trim().Length == 0 ? new JsonObject() : Parse(body, fail, "a streamed event");
        var index = Int(e["contentBlockIndex"]) ?? 0;
        if (name == "contentBlockStart" && Prop(e["start"], "toolUse") is { } tu)
        {
            asm.Fragment(index, Str(Prop(tu, "toolUseId")), Str(Prop(tu, "name")));
        }
        else if (name == "contentBlockDelta")
        {
            var delta = e["delta"];
            asm.Text(Str(Prop(delta, "text")));
            asm.Reasoning(Str(Prop(Prop(delta, "reasoningContent"), "text")));
            if (Prop(delta, "toolUse") is { } toolUse) asm.Fragment(index, args: Str(Prop(toolUse, "input")));
        }
        else if (name == "messageStop" && Str(e["stopReason"]) is { Length: > 0 } stop)
        {
            asm.Turn.FinishReason = stop;
        }
        else if (name == "metadata" && e["usage"] is JsonObject usage)
        {
            ReadBedrockUsage(asm, usage);
        }
    }

    private static Exception BedrockStreamException(EventStreamFrame frame, IStreamFailures fail, string body)
    {
        frame.Headers.TryGetValue(":exception-type", out var exceptionType);
        if (exceptionType is null) frame.Headers.TryGetValue(":error-code", out exceptionType);
        var type = exceptionType ?? "";
        var message = body.Trim().Length == 0 ? "" : Str(Parse(body, fail, "an exception frame")["message"]) ?? "";
        return fail.ProviderError(StatusOfStreamError(type: type, message: message), new JsonObject { ["type"] = type, ["message"] = message }.ToJsonString());
    }

    private static void ReadBedrockUsage(Assembler asm, JsonObject usage)
    {
        var read = Int(usage["cacheReadInputTokens"]);
        var write = Int(usage["cacheWriteInputTokens"]);
        var input = Int(usage["inputTokens"]);
        asm.Usage(input is null && read is null && write is null ? null : (input ?? 0) + (read ?? 0) + (write ?? 0), Int(usage["outputTokens"]), read, write);
    }
}
