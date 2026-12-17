// Checks a value against run.schema.json with no dependencies (the trace command skips
// records that do not
// validate). A port of runRecordProblems in @syncfusion/ai-contract: it interprets only the
// keywords run.schema.json
// uses, and a test fails on any keyword it does not know.
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Syncfusion.AI.Contract;

/// <summary>
/// Checks parsed JSON against the vendored <c>run.schema.json</c>.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using System.Text.Json;
///
/// using var document = JsonDocument.Parse("""{"id":"run-1"}""");
/// var problems = RunRecordValidator.GetProblems(document.RootElement);
/// Console.WriteLine(problems.Count &gt; 0); // True
/// </code>
/// </example>
/// <seealso cref="RunResult"/>
public static class RunRecordValidator
{
    private static readonly Lazy<JsonElement> Schema = new(() =>
    {
        using var stream = typeof(RunRecordValidator).Assembly.GetManifestResourceStream("Syncfusion.AI.Contract.run.schema.json")
            ?? throw new InvalidOperationException("run.schema.json is not embedded in Syncfusion.AI.Contract.");
        return JsonDocument.Parse(stream).RootElement.Clone();
    });

    private static readonly Dictionary<string, Regex> Patterns = new(StringComparer.Ordinal);

    /// <summary>
    /// The schema the records are checked against: <c>contract/schema/run.schema.json</c>.
    /// </summary>
    /// <seealso cref="RunRecordValidator"/>
    public static JsonElement RunSchema => Schema.Value;

    /// <summary>
    /// Lists why a parsed JSON value is not a valid <see cref="RunRecord"/> under
    /// <c>run.schema.json</c>. An empty list means it is valid.
    /// </summary>
    /// <param name="value">
    /// The parsed JSON.
    /// </param>
    /// <returns>
    /// One line per problem, naming the JSON path and the rule; never the value itself.
    /// </returns>
    /// <example>
    /// <code>
    /// var problems = RunRecordValidator.GetProblems(JsonDocument.Parse(text).RootElement);
    /// if (problems.Count > 0) Console.Error.WriteLine(string.Join("\n", problems));
    /// </code>
    /// </example>
    /// <seealso cref="RunRecordValidator"/>
    public static IReadOnlyList<string> GetProblems(JsonElement value)
    {
        var problems = new List<string>();
        Check(value, Schema.Value, "", problems);
        return problems;
    }

    private static string TypeOf(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null => "null",
        JsonValueKind.Array => "array",
        JsonValueKind.Object => "object",
        JsonValueKind.String => "string",
        JsonValueKind.True or JsonValueKind.False => "boolean",
        _ => value.GetDouble() is var d && Math.Floor(d) == d && !double.IsInfinity(d) ? "integer" : "number",
    };

    private static bool SameJson(JsonElement a, JsonElement b) => JsonCanonicalizer.Canonicalize(a) == JsonCanonicalizer.Canonicalize(b);

    private static string At(string path) => path.Length == 0 ? "/" : path;

    private static Regex PatternFor(string pattern)
    {
        lock (Patterns)
        {
            // ECMAScript semantics, as the TypeScript validator and ajv use: \d is ASCII only, and
            // $ matches only at the
            // very end. A .NET $ also matches before a final newline, so an unescaped $ becomes \z.
            if (!Patterns.TryGetValue(pattern, out var regex))
            {
                var dotnet = Regex.Replace(pattern, @"(?<!\\)\\d", "[0-9]");
                dotnet = Regex.Replace(dotnet, @"(?<!\\)\$", @"\z");
                Patterns[pattern] = regex = new Regex(dotnet, RegexOptions.CultureInvariant);
            }
            return regex;
        }
    }

    private static void Check(JsonElement value, JsonElement schema, string path, List<string> problems)
    {
        if (schema.TryGetProperty("$ref", out var reference)) CheckReference(value, reference, path, problems);
        if (schema.TryGetProperty("type", out var type) && !CheckType(value, type, path, problems)) return;
        CheckEnumAndConst(value, schema, path, problems);
        switch (value.ValueKind)
        {
            case JsonValueKind.String:
                CheckString(value, schema, path, problems);
                break;
            case JsonValueKind.Number:
                CheckNumber(value, schema, path, problems);
                break;
            case JsonValueKind.Array:
                CheckArray(value, schema, path, problems);
                break;
            case JsonValueKind.Object:
                CheckObject(value, schema, path, problems);
                break;
        }
        if (schema.TryGetProperty("allOf", out var allOf))
        {
            foreach (var part in allOf.EnumerateArray()) Check(value, part, path, problems);
        }
        if (schema.TryGetProperty("if", out var condition)) CheckConditional(value, schema, condition, path, problems);
    }

    private static void CheckReference(JsonElement value, JsonElement reference, string path, List<string> problems)
    {
        var name = reference.GetString()!.Replace("#/$defs/", "", StringComparison.Ordinal);
        if (!Schema.Value.GetProperty("$defs").TryGetProperty(name, out var target))
            throw new InvalidOperationException($"run.schema.json: unknown $ref {reference.GetString()}");
        Check(value, target, path, problems);
    }

    private static bool CheckType(JsonElement value, JsonElement type, string path, List<string> problems)
    {
        var allowed = type.ValueKind == JsonValueKind.Array ? type.EnumerateArray().Select(t => t.GetString()!).ToList() : [type.GetString()!];
        var actual = TypeOf(value);
        if (!allowed.Contains(actual) && !(actual == "integer" && allowed.Contains("number")))
        {
            problems.Add($"{At(path)}: must be {string.Join(" or ", allowed)}");
            return false;
        }
        return true;
    }

    private static void CheckEnumAndConst(JsonElement value, JsonElement schema, string path, List<string> problems)
    {
        if (schema.TryGetProperty("enum", out var options) && !options.EnumerateArray().Any(option => SameJson(value, option)))
            problems.Add($"{At(path)}: must be one of {JsonCanonicalizer.Canonicalize(options)}");
        if (schema.TryGetProperty("const", out var constant) && !SameJson(value, constant))
            problems.Add($"{At(path)}: must be {JsonCanonicalizer.Canonicalize(constant)}");
    }

    private static void CheckString(JsonElement value, JsonElement schema, string path, List<string> problems)
    {
        var text = value.GetString()!;
        var length = text.EnumerateRunes().Count();
        if (schema.TryGetProperty("minLength", out var min) && length < min.GetInt32()) problems.Add($"{path}: too short");
        if (schema.TryGetProperty("maxLength", out var max) && length > max.GetInt32()) problems.Add($"{path}: too long");
        if (schema.TryGetProperty("pattern", out var pattern) && !PatternFor(pattern.GetString()!).IsMatch(text))
            problems.Add($"{path}: does not match {pattern.GetString()}");
    }

    private static void CheckNumber(JsonElement value, JsonElement schema, string path, List<string> problems)
    {
        var number = value.GetDouble();
        if (schema.TryGetProperty("minimum", out var min) && number < min.GetDouble()) problems.Add($"{path}: below {min.GetRawText()}");
        if (schema.TryGetProperty("maximum", out var max) && number > max.GetDouble()) problems.Add($"{path}: above {max.GetRawText()}");
    }

    private static void CheckArray(JsonElement value, JsonElement schema, string path, List<string> problems)
    {
        var count = value.GetArrayLength();
        if (schema.TryGetProperty("minItems", out var min) && count < min.GetInt32()) problems.Add($"{path}: too few items");
        if (schema.TryGetProperty("maxItems", out var max) && count > max.GetInt32()) problems.Add($"{path}: too many items");
        if (schema.TryGetProperty("items", out var items))
        {
            var index = 0;
            foreach (var item in value.EnumerateArray()) Check(item, items, $"{path}/{index++}", problems);
        }
    }

    private static void CheckObject(JsonElement value, JsonElement schema, string path, List<string> problems)
    {
        if (schema.TryGetProperty("required", out var required))
        {
            foreach (var key in required.EnumerateArray())
                if (!value.TryGetProperty(key.GetString()!, out _)) problems.Add($"{At(path)}: missing {key.GetString()}");
        }
        var hasProperties = schema.TryGetProperty("properties", out var properties);
        var hasAdditional = schema.TryGetProperty("additionalProperties", out var additional);
        foreach (var property in value.EnumerateObject())
        {
            if (hasProperties && properties.TryGetProperty(property.Name, out var known))
                Check(property.Value, known, $"{path}/{property.Name}", problems);
            else if (hasAdditional && additional.ValueKind == JsonValueKind.False)
                problems.Add($"{At(path)}: unknown property {property.Name}");
            else if (hasAdditional && additional.ValueKind == JsonValueKind.Object)
                Check(property.Value, additional, $"{path}/{property.Name}", problems);
        }
    }

    private static void CheckConditional(JsonElement value, JsonElement schema, JsonElement condition, string path, List<string> problems)
    {
        var failed = new List<string>();
        Check(value, condition, path, failed);
        if (failed.Count == 0 && schema.TryGetProperty("then", out var then)) Check(value, then, path, problems);
    }
}
