namespace Syncfusion.AI.Providers;

/// <summary>
/// Keys the SDK owns per provider (RG-05 R7.6). Provider options may not set them.
/// </summary>
internal static class ProviderOptionKeys
{
    private static readonly string[] OpenAi = { "model", "messages", "tools", "tool_choice", "stream", "stream_options" };

    /// <summary>
    /// Top-level request keys that <c>ProviderOptions[kind]</c> cannot set, by provider kind.
    /// </summary>
    internal static readonly IReadOnlyDictionary<string, IReadOnlyCollection<string>> Reserved =
        new Dictionary<string, IReadOnlyCollection<string>>
        {
            ["openai"] = OpenAi,
            ["foundry-local"] = OpenAi,
            ["azure"] = OpenAi,
            ["anthropic"] = new[] { "model", "messages", "system", "tools", "tool_choice", "stream" },
            ["gemini"] = new[] { "contents", "systemInstruction", "tools", "toolConfig" },
            ["bedrock"] = new[] { "messages", "system", "toolConfig" },
            ["ollama"] = new[] { "model", "messages", "tools", "stream" },
        };

    /// <summary>
    /// Other kinds whose options a provider reads first, so its own key wins.
    /// </summary>
    internal static readonly IReadOnlyDictionary<string, IReadOnlyCollection<string>> Aliases =
        new Dictionary<string, IReadOnlyCollection<string>>
        {
            ["azure"] = new[] { "openai" },
            ["foundry-local"] = new[] { "openai" },
        };
}
