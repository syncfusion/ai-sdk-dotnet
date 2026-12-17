using System.Text.Json;
using System.Text.Json.Nodes;

namespace Syncfusion.AI.Core;

/// <summary>
/// Replaces <c>{{name}}</c> placeholders in text with values from a dictionary.
/// </summary>
/// <remarks>
/// Names may use dots to reach nested values, such as <c>{{user.name}}</c>. The names
/// <c>system.current_time</c> and
/// <c>system.current_date</c> are always available. Replacement runs once, so a value that contains
/// a
/// placeholder is not expanded again. This prevents template injection.
/// </remarks>
/// <example>
/// <code>
/// var text = ContextPlaceholderResolver.Resolve(
///     "Hello {{user.name}}, today is {{system.current_date}}.",
///     new Dictionary&lt;string, object?&gt; { ["user"] = new Dictionary&lt;string,
///         object?&gt; { ["name"] = "Ada" } });
/// </code>
/// </example>
/// <seealso cref="ContextPlaceholderMode"/>
public static class ContextPlaceholderResolver
{
    private static readonly System.Text.RegularExpressions.Regex PlaceholderRegex = new(
        @"\{\{\s*([a-zA-Z0-9_]+(?:\.[a-zA-Z0-9_]+)*)\s*\}\}",
        System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// Fills the placeholders in a template.
    /// </summary>
    /// <param name="template">
    /// The template text.
    /// </param>
    /// <param name="context">
    /// Values to substitute, or <c>null</c>.
    /// </param>
    /// <param name="unresolvedMode">
    /// What to do with placeholders that have no value. Defaults to
    /// <see cref="ContextPlaceholderMode.KeepLiteral"/>.
    /// </param>
    /// <param name="nowUtc">
    /// The time to use for <c>system.current_time</c> and <c>system.current_date</c>, or
    /// <c>null</c> for the current time.
    /// </param>
    /// <returns>
    /// The filled text, or an empty string if the template is empty.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// <paramref name="unresolvedMode"/> is <see cref="ContextPlaceholderMode.ThrowError"/> and a
    /// placeholder has no value.
    /// </exception>
    /// <seealso cref="ContextPlaceholderResolver"/>
    /// <seealso cref="ContextPlaceholderMode"/>
    public static string Resolve(
        string template,
        IReadOnlyDictionary<string, object?>? context = null,
        ContextPlaceholderMode unresolvedMode = ContextPlaceholderMode.KeepLiteral,
        DateTimeOffset? nowUtc = null)
    {
        if (string.IsNullOrEmpty(template))
            return string.Empty;

        var missing = new List<string>();
        var currentNow = nowUtc ?? DateTimeOffset.UtcNow;

        // Single-pass replacement: resolved strings are NEVER recursively re-expanded (prevents
        // template injection)
        var resolved = PlaceholderRegex.Replace(template, match =>
        {
            var path = match.Groups[1].Value;
            if (TryResolvePath(path, context, currentNow, out var value) && value is not null)
                return value;

            if (unresolvedMode == ContextPlaceholderMode.ThrowError)
            {
                missing.Add(path);
                return match.Value;
            }

            return unresolvedMode == ContextPlaceholderMode.TagUnresolved
                ? $"[UNRESOLVED:{path}]"
                : match.Value;
        });

        if (missing.Count > 0)
            throw new InvalidOperationException($"Missing required placeholder variables: {string.Join(", ", missing)}");

        return resolved;
    }

    private static bool TryResolvePath(
        string path,
        IReadOnlyDictionary<string, object?>? context,
        DateTimeOffset nowUtc,
        out string? value)
    {
        value = null;
        if (string.Equals(path, "system.current_time", StringComparison.Ordinal))
        {
            value = nowUtc.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", System.Globalization.CultureInfo.InvariantCulture);
            return true;
        }
        if (string.Equals(path, "system.current_date", StringComparison.Ordinal))
        {
            value = nowUtc.UtcDateTime.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            return true;
        }

        if (context is null)
            return false;

        if (context.TryGetValue(path, out var direct) && direct is not null)
        {
            value = FormatScalar(direct);
            return true;
        }

        var segments = path.Split('.');
        object? current = context;
        foreach (var seg in segments)
        {
            if (current is IReadOnlyDictionary<string, object?> roDict && roDict.TryGetValue(seg, out var nextRo))
            {
                current = nextRo;
            }
            else if (current is IDictionary<string, object?> dict && dict.TryGetValue(seg, out var nextDict))
            {
                current = nextDict;
            }
            else if (current is IReadOnlyDictionary<string, string> strDict && strDict.TryGetValue(seg, out var nextStr))
            {
                current = nextStr;
            }
            else if (current is JsonElement el && el.ValueKind == JsonValueKind.Object && el.TryGetProperty(seg, out var nextEl))
            {
                current = nextEl;
            }
            else if (current is JsonObject jObj && jObj.TryGetPropertyValue(seg, out var nextNode))
            {
                current = nextNode;
            }
            else
            {
                return false;
            }
        }

        if (current is null)
            return false;

        value = FormatScalar(current);
        return true;
    }

    private static string FormatScalar(object raw) => raw switch
    {
        string s => s,
        JsonElement el => el.ValueKind == JsonValueKind.String ? el.GetString() ?? "" : el.GetRawText(),
        JsonValue jv when jv.TryGetValue<string>(out var js) => js,
        JsonNode jn => jn.ToJsonString(),
        IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => raw.ToString() ?? "",
    };
}
