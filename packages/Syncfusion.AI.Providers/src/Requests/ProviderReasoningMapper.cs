using System.Text.Json;

namespace Syncfusion.AI.Providers;

/// <summary>
/// Translates a reasoning effort into the settings each provider expects.
/// </summary>
internal static class ProviderReasoningMapper
{
    /// <summary>
    /// Gets the reasoning settings for a provider or model.
    /// </summary>
    /// <param name="providerOrModel">
    /// The provider or model name.
    /// </param>
    /// <param name="effort">
    /// The effort, such as <c>minimal</c>, <c>low</c>, <c>medium</c> or <c>high</c>. <c>null</c>
    /// means <c>medium</c>.
    /// </param>
    /// <returns>
    /// The request settings as JSON, in the form the provider expects.
    /// </returns>
    public static JsonElement Map(string providerOrModel, string? effort)
    {
        var target = (providerOrModel ?? "").Trim().ToLowerInvariant();
        var rawEffort = (effort ?? "medium").Trim().ToLowerInvariant();
        var normalizedEffort = rawEffort switch
        {
            "minimal" => "minimal",
            "low" => "low",
            "medium" => "medium",
            "high" => "high",
            "max" => "max",
            _ => "medium",
        };

        // Claude 4.6 Adaptive (claude-*-4-6*)
        if (target.Contains("4-6", StringComparison.Ordinal) || target.Contains("4.6", StringComparison.Ordinal))
        {
            var adaptiveEffort = normalizedEffort switch
            {
                "minimal" or "low" => "low",
                "high" or "max" => "high",
                _ => "medium",
            };
            return SerializeToElement(new
            {
                thinking = new { type = "adaptive" },
                output_config = new { effort = adaptiveEffort },
            });
        }

        // Anthropic / Bedrock Claude 3.7 & 4
        if (target.Contains("claude", StringComparison.Ordinal) || target.Contains("anthropic", StringComparison.Ordinal) || target.Contains("bedrock", StringComparison.Ordinal))
        {
            var budget = normalizedEffort switch
            {
                "minimal" or "low" => 2048,
                "medium" => 8192,
                "high" => 16384,
                "max" => 32000,
                _ => 8192,
            };
            return SerializeToElement(new
            {
                thinking = new { type = "enabled", budget_tokens = budget },
            });
        }

        // Google Gemini 3 (gemini-3-*)
        if (target.Contains("gemini-3", StringComparison.Ordinal))
        {
            var level = normalizedEffort switch
            {
                "minimal" or "low" => "LOW",
                "high" or "max" => "HIGH",
                _ => "MEDIUM",
            };
            return SerializeToElement(new { thinkingLevel = level });
        }

        // Google Gemini 2.5 (gemini-2.5-*)
        if (target.Contains("gemini", StringComparison.Ordinal))
        {
            var budget = normalizedEffort switch
            {
                "minimal" when target.Contains("flash", StringComparison.Ordinal) => 0,
                "minimal" or "low" => 1024,
                "medium" => 8192,
                "high" or "max" => 24576,
                _ => 8192,
            };
            return SerializeToElement(new { thinkingBudget = budget });
        }

        // OpenAI chat completions (o1, o3, o4-mini, gpt-5): `reasoning_effort`, with no summary
        // option. `max` is sent as `high`.
        return SerializeToElement(new
        {
            reasoning_effort = normalizedEffort == "max" ? "high" : normalizedEffort,
        });
    }

    private static JsonElement SerializeToElement(object value)
    {
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(value));
        return doc.RootElement.Clone();
    }
}
