using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private static readonly string[][] ChatCompletionsSampling =
    [
        ["top_p"], [], ["seed"], ["stop"], ["presence_penalty"], ["frequency_penalty"],
    ];

    /// <summary>
    /// Where each sampling setting goes per provider kind, in the order TopP, TopK, Seed,
    /// StopSequences, PresencePenalty, FrequencyPenalty. An empty path is a setting the provider
    /// has no field for.
    /// </summary>
    private static readonly Dictionary<string, string[][]> SamplingWire = new(StringComparer.Ordinal)
    {
        ["openai"] = ChatCompletionsSampling,
        ["azure"] = ChatCompletionsSampling,
        ["foundry-local"] = ChatCompletionsSampling,
        ["anthropic"] = [["top_p"], ["top_k"], [], ["stop_sequences"], [], []],
        ["gemini"] = [["generationConfig", "topP"], ["generationConfig", "topK"], ["generationConfig", "seed"], ["generationConfig", "stopSequences"], ["generationConfig", "presencePenalty"], ["generationConfig", "frequencyPenalty"]],
        ["bedrock"] = [["inferenceConfig", "topP"], [], [], ["inferenceConfig", "stopSequences"], [], []],
        ["ollama"] = [["options", "top_p"], ["options", "top_k"], ["options", "seed"], ["options", "stop"], ["options", "presence_penalty"], ["options", "frequency_penalty"]],
    };

    private static readonly string[] SamplingWarnings =
        ["top_p_unsupported", "top_k_unsupported", "seed_unsupported", "stop_sequences_unsupported", "presence_penalty_unsupported", "frequency_penalty_unsupported"];

    private static readonly System.Text.RegularExpressions.Regex DefaultTemperatureOnlyModel = new(@"^(?:o[134]|gpt-5)(?:[-._\d]|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>
    /// Step 3 helper: sets a number at <c>group.key</c> after the merge, keeping the sibling keys
    /// that <c>ProviderOptions</c> set (RG-02).
    /// </summary>
    private static void SetNested(JsonObject body, string group, string key, int? value)
    {
        if (value is null) return;
        var target = body[group] as JsonObject ?? new JsonObject();
        target[key] = value.Value;
        body[group] = target;
    }

    /// <summary>
    /// Step 3 helper for a provider that takes the values in a group: the run's temperature and the
    /// length cap.
    /// </summary>
    private static JsonObject WithGroupedSettings(JsonObject body, string group, string temperatureKey, string maxKey, bool temperatureBlocked)
    {
        var temperature = temperatureBlocked ? null : ModelCallScopes.CallSettings?.Temperature;
        if (temperature is { } t)
        {
            var target = body[group] as JsonObject ?? new JsonObject();
            target[temperatureKey] = t;
            body[group] = target;
        }
        SetNested(body, group, maxKey, EffectiveMaxOutputTokens());
        return body;
    }

    /// <summary>
    /// Applies the run's sampling settings after the merge where the provider takes them; a setting
    /// the provider has no field for is dropped with a warning.
    /// </summary>
    private static void ApplySampling(JsonObject body, string kind)
    {
        if (ModelCallScopes.CallSettings is not { } settings || !SamplingWire.TryGetValue(kind, out var wire)) return;
        JsonNode?[] values =
        [
            settings.TopP is { } topP ? JsonValue.Create(topP) : null,
            settings.TopK is { } topK ? JsonValue.Create(topK) : null,
            settings.Seed is { } seed ? JsonValue.Create(seed) : null,
            settings.StopSequences is { } stops ? new JsonArray(stops.Select(s => (JsonNode?)JsonValue.Create(s)).ToArray()) : null,
            settings.PresencePenalty is { } presence ? JsonValue.Create(presence) : null,
            settings.FrequencyPenalty is { } frequency ? JsonValue.Create(frequency) : null,
        ];
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] is not { } value) continue;
            var path = wire[i];
            if (path.Length == 0) { ModelCallScopes.AddWarning(SamplingWarnings[i]); continue; }
            var target = body;
            for (var depth = 0; depth < path.Length - 1; depth++)
                target = target[path[depth]] as JsonObject ?? (JsonObject)(target[path[depth]] = new JsonObject())!;
            target[path[^1]] = value;
        }
    }

    /// <summary>
    /// <c>true</c> when the model does not take a temperature (the registration's
    /// <see cref="ModelCapabilities.Temperature"/>, else the default by kind and model id); warns
    /// <c>temperature_unsupported</c> when the run set one.
    /// </summary>
    private bool TemperatureBlocked(string kind, string name, string modelId)
    {
        var mode = Providers.TryGetValue(name, out var record) ? record.Capabilities?.Temperature : null;
        mode ??= kind is "openai" or "azure" && DefaultTemperatureOnlyModel.IsMatch(modelId) ? "default-only" : "any";
        if (mode == "any") return false;
        if (ModelCallScopes.CallSettings?.Temperature is not null) ModelCallScopes.AddWarning("temperature_unsupported");
        return true;
    }
}
