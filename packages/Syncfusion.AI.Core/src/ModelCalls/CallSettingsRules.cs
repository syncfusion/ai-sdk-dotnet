using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Validates and merges the per-call model settings of a run.
/// </summary>
internal static class CallSettingsRules
{
    /// <summary>
    /// Throws before any model call when a value is out of range (RG-02 D4).
    /// </summary>
    internal static void ValidateCallSettings(ModelCallSettings? settings)
    {
        if (settings is null) return;
        if (settings.Temperature is { } t && !(double.IsFinite(t) && t >= 0))
            throw new ArgumentOutOfRangeException(nameof(settings), t, "temperature must be a finite number of at least 0.");
        if (settings.MaxOutputTokens is { } m && m < 1)
            throw new ArgumentOutOfRangeException(nameof(settings), m, "maxOutputTokens must be an integer of at least 1.");
        if (settings.TopP is { } topP && !(topP >= 0 && topP <= 1))
            throw new ArgumentOutOfRangeException(nameof(settings), topP, "topP must be a number from 0 to 1.");
        if (settings.TopK is { } topK && topK < 1)
            throw new ArgumentOutOfRangeException(nameof(settings), topK, "topK must be an integer of at least 1.");
        if (settings.PresencePenalty is { } presence && !(presence >= -2 && presence <= 2))
            throw new ArgumentOutOfRangeException(nameof(settings), presence, "presencePenalty must be a number from -2 to 2.");
        if (settings.FrequencyPenalty is { } frequency && !(frequency >= -2 && frequency <= 2))
            throw new ArgumentOutOfRangeException(nameof(settings), frequency, "frequencyPenalty must be a number from -2 to 2.");
        if (settings.MaxRetries is { } retries && retries < 0)
            throw new ArgumentOutOfRangeException(nameof(settings), retries, "maxRetries must be an integer of at least 0.");
        if (settings.StopSequences is { } stops && stops.Any(string.IsNullOrEmpty))
            throw new ArgumentOutOfRangeException(nameof(settings), "stopSequences must be non-empty strings.");
    }

    /// <summary>
    /// RG-09 D3: a named tool must be visible to the run, and <c>required</c> needs at least one
    /// visible tool. Throws before any model call.
    /// </summary>
    internal static void ValidateToolChoice(ToolChoice? choice, HashSet<string> visible)
    {
        if (choice is null) return;
        if (choice.Kind == ToolChoiceKind.Tool && !visible.Contains(choice.ToolName!))
            throw new ArgumentException($"toolChoice names the tool '{choice.ToolName}', which is not registered or not visible to this run.", "toolChoice");
        if (choice.Kind == ToolChoiceKind.Required && visible.Count == 0)
            throw new ArgumentException("toolChoice 'required' needs at least one tool visible to this run.", "toolChoice");
    }

    internal static ModelCallSettings? ResolveCallSettings(ModelCallSettings? defaults, ModelCallSettings? own)
    {
        ValidateCallSettings(defaults);
        ValidateCallSettings(own);
        var temperature = own?.Temperature ?? defaults?.Temperature;
        var maxOutputTokens = own?.MaxOutputTokens ?? defaults?.MaxOutputTokens;
        var toolChoice = own?.ToolChoice ?? defaults?.ToolChoice;
        var reasoning = own?.Reasoning ?? defaults?.Reasoning;
        var baseOptions = defaults?.ProviderOptions;
        var ownOptions = own?.ProviderOptions;
        IReadOnlyDictionary<string, string>? headers = defaults?.Headers is null ? own?.Headers
            : own?.Headers is null ? defaults.Headers
            : defaults.Headers.Concat(own.Headers).GroupBy(p => p.Key, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Last().Key, g => g.Last().Value, StringComparer.OrdinalIgnoreCase);
        var resolved = new ModelCallSettings {
            Temperature = temperature, MaxOutputTokens = maxOutputTokens, ToolChoice = toolChoice, Reasoning = reasoning,
            TopP = own?.TopP ?? defaults?.TopP, TopK = own?.TopK ?? defaults?.TopK, Seed = own?.Seed ?? defaults?.Seed,
            StopSequences = own?.StopSequences ?? defaults?.StopSequences,
            PresencePenalty = own?.PresencePenalty ?? defaults?.PresencePenalty, FrequencyPenalty = own?.FrequencyPenalty ?? defaults?.FrequencyPenalty,
            Headers = headers, MaxRetries = own?.MaxRetries ?? defaults?.MaxRetries };
        if (baseOptions is null && ownOptions is null)
            return resolved == new ModelCallSettings() ? null : resolved;
        var merged = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var source in new[] { baseOptions, ownOptions })
        {
            if (source is null) continue;
            foreach (var (kind, fragment) in source)
            {
                if (merged.TryGetValue(kind, out var existing)) MergeInto(existing, fragment);
                else merged[kind] = (JsonObject)fragment.DeepClone();
            }
        }
        return resolved with { ProviderOptions = merged };
    }

    private static void MergeInto(JsonObject target, JsonObject source)
    {
        foreach (var (key, value) in source)
        {
            if (value is JsonObject incoming && target[key] is JsonObject existing) MergeInto(existing, incoming);
            else target[key] = value?.DeepClone();
        }
    }
}
