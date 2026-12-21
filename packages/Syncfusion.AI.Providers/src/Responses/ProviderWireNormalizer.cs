namespace Syncfusion.AI.Providers;

/// <summary>
/// Converts provider-specific values to one common form.
/// </summary>
/// <seealso cref="ModelCapabilities"/>
public static partial class ProviderWireNormalizer
{
    /// <summary>
    /// Converts a provider's finish reason to <c>stop</c>, <c>length</c>, <c>tool_calls</c>,
    /// <c>content_filter</c>, <c>error</c> or <c>other</c>.
    /// </summary>
    /// <param name="nativeFinishReason">
    /// The provider's value, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The common value and a warning. The warning is <c>null</c> unless the provider's value is
    /// unknown, in which case <c>other</c> is used.
    /// </returns>
    /// <seealso cref="ProviderWireNormalizer"/>
    public static (string NormalizedFinishReason, string? Warning) NormalizeFinishReason(string? nativeFinishReason)
    {
        var raw = (nativeFinishReason ?? "").Trim();
        var lower = raw.ToLowerInvariant();
        return lower switch
        {
            "" or "stop" or "end_turn" or "stop_sequence" or "max_stop_sequence" => ("stop", null),
            "length" or "max_tokens" or "max_output_tokens" => ("length", null),
            "tool_calls" or "tool_use" or "function_call" => ("tool_calls", null),
            "content_filter" or "refusal" or "safety" or "recitation" or "blocklist" or "prohibited_content" or "spii"
                or "guardrail_intervened" or "content_filtered" => ("content_filter", null),
            "malformed_function_call" or "error" => ("error", null),
            "other" or "pause_turn" => ("other", null),
            _ => ("other", $"unmapped_finish_reason:{raw}"),
        };
    }
}
