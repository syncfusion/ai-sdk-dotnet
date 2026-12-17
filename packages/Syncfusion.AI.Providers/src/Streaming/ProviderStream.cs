// Incremental readers for the streamed answers of the built-in provider kinds
// (gs2-provider-token-streaming).
// Three wire formats: server-sent events (openai, azure, foundry-local, anthropic, gemini), NDJSON
// (ollama) and the
// AWS event stream (bedrock). The rules are the same as the TypeScript readers
// (ai-core/src/provider-stream.ts).
// No dependency: no System.Net.ServerSentEvents, no NuGet package.

namespace Syncfusion.AI.Providers;

internal static partial class ProviderStream
{
    /// <summary>
    /// The HTTP status a provider's in-stream error stands for, read from its type, code and
    /// message.
    /// </summary>
    internal static int StatusOfStreamError(string? type = null, string? stringCode = null, int? numericCode = null, string? status = null, string? message = null)
    {
        if (numericCode is >= 400 and <= 599) return numericCode.Value;
        var text = $"{type} {stringCode} {status} {message}".ToLowerInvariant();
        if (System.Text.RegularExpressions.Regex.IsMatch(text, "rate.?limit|throttl|too many|resource.?exhausted|quota")) return 429;
        if (text.Contains("overloaded", StringComparison.Ordinal)) return 529;
        if (System.Text.RegularExpressions.Regex.IsMatch(text, "authentication|unauthor|api.?key")) return 401;
        if (System.Text.RegularExpressions.Regex.IsMatch(text, "permission|access.?denied|forbidden")) return 403;
        if (System.Text.RegularExpressions.Regex.IsMatch(text, "not.?found|does not exist")) return 404;
        if (System.Text.RegularExpressions.Regex.IsMatch(text, "invalid.?request|validation|bad request")) return 400;
        return 500;
    }

    /// <summary>
    /// The media types a streamed answer of each kind arrives as. Any other type means the server
    /// answered with a whole JSON body.
    /// </summary>
    internal static bool IsStreamedContentType(string kind, string? contentType)
    {
        var type = (contentType ?? "").ToLowerInvariant();
        if (kind == "bedrock") return type.Contains("eventstream", StringComparison.Ordinal);
        if (kind == "ollama") return type.Contains("ndjson", StringComparison.Ordinal) || type.Contains("jsonl", StringComparison.Ordinal) || type.Contains("x-json-stream", StringComparison.Ordinal);
        return type.Contains("event-stream", StringComparison.Ordinal);
    }
}
