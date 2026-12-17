using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Syncfusion.AI.Core;

/// <summary>
/// The JSON Schema subset used for tool arguments and structured output (the shared
/// <c>tool-schema-subset.json</c> contract). Pattern checks live here, in Core.
/// </summary>
internal static class ToolInputSchema
{
    internal const int PatternMaxLength = 256;
    internal const int StringMatchMaxLength = 10_000;
    internal const int MaxViolations = 10;

    internal static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);

    private static readonly HashSet<string> Annotations = new(StringComparer.Ordinal)
    {
        "description", "title", "examples", "default", "deprecated", "$schema", "$id", "$comment", "nullable",
    };

    private static readonly HashSet<string> Supported = new(StringComparer.Ordinal)
    {
        "type", "properties", "required", "additionalProperties", "items", "prefixItems",
        "enum", "const", "minimum", "maximum", "exclusiveMinimum", "exclusiveMaximum",
        "multipleOf", "minLength", "maxLength", "pattern", "format", "minItems", "maxItems",
        "uniqueItems", "oneOf", "anyOf", "allOf", "$ref", "$defs",
    };

    private static readonly HashSet<string> TypeNames = new(StringComparer.Ordinal)
    {
        "object", "array", "string", "number", "integer", "boolean", "null",
    };

    // The keyword order of the contract `messages` list; the tie-break for violations that share a
    // pointer.
    private static readonly string[] KeywordOrder =
    {
        "type", "required", "additionalProperties", "enum", "const", "minimum", "exclusiveMinimum", "maximum",
        "exclusiveMaximum", "multipleOf", "minLength", "maxLength", "pattern", "patternTooLongToCheck", "format",
        "minItems", "maxItems", "uniqueItems", "oneOf", "anyOf", "refMissing", "booleanFalse",
    };

    private static readonly Regex DateText = new(@"^([0-9]{4})-([0-9]{2})-([0-9]{2})\z", RegexOptions.CultureInvariant);
    private static readonly Regex DateTimeText = new(@"^([0-9]{4})-([0-9]{2})-([0-9]{2})T([0-9]{2}):([0-9]{2}):([0-9]{2})(\.[0-9]+)?(Z|[+-][0-9]{2}:[0-9]{2})\z", RegexOptions.CultureInvariant);
    private static readonly Regex EmailText = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+\z", RegexOptions.CultureInvariant);
    private static readonly Regex UriText = new(@"^[A-Za-z][A-Za-z0-9+.-]*:\S+\z", RegexOptions.CultureInvariant);
    private static readonly Regex UuidText = new(@"^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\z", RegexOptions.CultureInvariant);

    private static readonly JsonSerializerOptions CompactOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly record struct Violation(string Keyword, string Pointer, string Message);

    /// <summary>
    /// The schema to send to a provider. A root object with <c>properties</c> and no <c>type</c>
    /// gets <c>"type": "object"</c>, as Azure requires.
    /// The caller's string is not changed; <c>null</c> stays <c>null</c>.
    /// </summary>
    internal static string? NormalizeOutputSchema(string? schemaJson)
    {
        if (string.IsNullOrWhiteSpace(schemaJson)) return schemaJson;
        if (System.Text.Json.Nodes.JsonNode.Parse(schemaJson) is not System.Text.Json.Nodes.JsonObject root) return schemaJson;
        if (!root.ContainsKey("properties") || root.ContainsKey("type")) return schemaJson;
        root["type"] = "object";
        return root.ToJsonString(CompactOptions);
    }

    // ---- registration
    // -------------------------------------------------------------------------------------------

    /// <summary>
    /// Unsupported keywords and rejected patterns. Empty when the schema may be registered.
    /// </summary>
    internal static List<SchemaKeywordIssue> UnsupportedKeywords(JsonElement schema)
    {
        var issues = new List<SchemaKeywordIssue>();
        WalkKeywords(schema, "", issues);
        WalkPatterns(schema, "", issues);
        return issues;
    }

    /// <summary>
    /// True when a pattern is too long, has a nested quantifier, or does not compile.
    /// </summary>
    internal static bool PatternRejected(string pattern)
    {
        if (pattern.Length > PatternMaxLength || HasNestedQuantifier(pattern) || HasOverlappingAlternation(pattern)) return true;
        return Compile(pattern) is null;
    }

    /// <summary>
    /// A repeated group whose alternatives can start with the same character, such as <c>(a|a)*</c>
    /// or <c>(a|ab)+</c>. <c>(foo|bar)+</c> is accepted. A class, <c>.</c> or a class escape as the
    /// first atom counts as overlapping.
    /// </summary>
    internal static bool HasOverlappingAlternation(string pattern)
    {
        var stack = new Stack<List<int>>();
        var n = pattern.Length;
        for (var i = 0; i < n; i++)
        {
            var ch = pattern[i];
            if (ch == '\\') { i++; continue; }
            if (ch == '[')
            {
                i++;
                if (i < n && pattern[i] == '^') i++;
                if (i < n && pattern[i] == ']') i++;
                while (i < n && pattern[i] != ']') i += pattern[i] == '\\' ? 2 : 1;
                continue;
            }
            if (ch == '(')
            {
                var bodyStart = i + 1;
                if (bodyStart + 1 < n && pattern[bodyStart] == '?' && pattern[bodyStart + 1] == ':') bodyStart += 2;
                stack.Push([bodyStart]);
            }
            else if (ch == '|')
            {
                if (stack.Count > 0) stack.Peek().Add(i + 1);
            }
            else if (ch == ')')
            {
                if (stack.Count == 0) continue;
                var alternatives = stack.Pop();
                if (alternatives.Count < 2 || i + 1 >= n) continue;
                if (QuantifierEnd(pattern, i + 1) == -1 || pattern[i + 1] == '?') continue;
                var atoms = alternatives.Select(start => FirstAtom(pattern, start)).ToList();
                if (atoms.Any(atom => atom is null) || atoms.Distinct(StringComparer.Ordinal).Count() < atoms.Count) return true;
            }
        }
        return false;
    }

    private static string? FirstAtom(string pattern, int start)
    {
        if (start >= pattern.Length) return null;
        var ch = pattern[start];
        if (ch is '|' or ')' or '.' or '[' or '(') return null;
        if (ch != '\\') return ch.ToString();
        if (start + 1 >= pattern.Length) return null;
        var next = pattern[start + 1];
        return "dDwWsSbB0123456789".Contains(next, StringComparison.Ordinal) ? null : "\\" + next;
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Regex?> CompiledPatterns = new(StringComparer.Ordinal);

    /// <summary>
    /// The compiled ECMAScript-mode pattern, cached; <c>null</c> when it does not compile.
    /// </summary>
    private static Regex? Compile(string pattern) => CompiledPatterns.GetOrAdd(pattern, static text =>
    {
        try { return new Regex(ToEcmaScript(text), RegexOptions.ECMAScript, MatchTimeout); }
        catch (ArgumentException) { return null; }
    });

    // .NET `$` also matches before a final line feed; ECMAScript `$` does not. Match only at the
    // very end.
    internal static string ToEcmaScript(string pattern)
    {
        var sb = new StringBuilder(pattern.Length);
        var inClass = false;
        for (var i = 0; i < pattern.Length; i++)
        {
            var ch = pattern[i];
            if (ch == '\\' && i + 1 < pattern.Length)
            {
                sb.Append(ch).Append(pattern[++i]);
                continue;
            }
            if (inClass)
            {
                if (ch == ']') inClass = false;
                sb.Append(ch);
                continue;
            }
            if (ch == '[') { inClass = true; sb.Append(ch); continue; }
            if (ch == '$') { sb.Append(@"(?![\s\S])"); continue; }
            sb.Append(ch);
        }
        return sb.ToString();
    }

    private static string IsQuantifierPattern = @"^\{\d+(,\d*)?\}$";

    private static int QuantifierEnd(string pattern, int index)
    {
        var ch = pattern[index];
        if (ch is '*' or '+' or '?') return index + 1;
        if (ch != '{') return -1;
        var close = pattern.IndexOf('}', index);
        if (close == -1 || !Regex.IsMatch(pattern.Substring(index, close - index + 1), IsQuantifierPattern, RegexOptions.CultureInvariant)) return -1;
        return close + 1;
    }

    /// <summary>
    /// A quantifier applied to a group that itself contains a quantifier.
    /// </summary>
    internal static bool HasNestedQuantifier(string pattern)
    {
        var i = 0;
        var n = pattern.Length;

        (bool Nested, bool Quantifier) Scan(char end)
        {
            var quantifier = false;
            var nested = false;
            while (i < n)
            {
                var ch = pattern[i];
                if (ch == '\\') { i += 2; continue; }
                if (ch == '[')
                {
                    i++;
                    if (i < n && pattern[i] == '^') i++;
                    if (i < n && pattern[i] == ']') i++;
                    while (i < n && pattern[i] != ']')
                    {
                        if (pattern[i] == '\\') i += 2;
                        else i++;
                    }
                    i++;
                    continue;
                }
                if (ch == '(')
                {
                    i++;
                    var inner = Scan(')');
                    var after = i < n ? QuantifierEnd(pattern, i) : -1;
                    if (after != -1)
                    {
                        i = after;
                        if (i < n && pattern[i] == '?') i++;
                        if (inner.Quantifier) nested = true;
                        quantifier = true;
                    }
                    else if (inner.Nested)
                    {
                        nested = true;
                    }
                    continue;
                }
                if (end != '\0' && ch == end) { i++; return (nested, quantifier); }
                var q = QuantifierEnd(pattern, i);
                if (q != -1)
                {
                    i = q;
                    if (i < n && pattern[i] == '?') i++;
                    quantifier = true;
                    continue;
                }
                i++;
            }
            return (nested, quantifier);
        }

        return Scan('\0').Nested;
    }

    private static string EscapePointer(string token) => token.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);

    private static string PointerOf(string baseText, string token) => baseText + "/" + EscapePointer(token);

    private static void WalkKeywords(JsonElement schema, string pointer, List<SchemaKeywordIssue> issues)
    {
        if (schema.ValueKind != JsonValueKind.Object) return;
        foreach (var property in schema.EnumerateObject())
        {
            if (Annotations.Contains(property.Name) || Supported.Contains(property.Name)) continue;
            issues.Add(new SchemaKeywordIssue(property.Name, pointer + "/" + property.Name));
        }
        if (schema.TryGetProperty("$ref", out var reference) && reference.ValueKind == JsonValueKind.String
            && !reference.GetString()!.StartsWith("#/", StringComparison.Ordinal))
            issues.Add(new SchemaKeywordIssue("$ref", pointer));
        foreach (var map in new[] { "properties", "$defs" })
        {
            if (schema.TryGetProperty(map, out var children) && children.ValueKind == JsonValueKind.Object)
                foreach (var child in children.EnumerateObject())
                    WalkKeywords(child.Value, $"{pointer}/{map}/{EscapePointer(child.Name)}", issues);
        }
        if (schema.TryGetProperty("items", out var items)) WalkKeywords(items, pointer + "/items", issues);
        if (schema.TryGetProperty("additionalProperties", out var additional)) WalkKeywords(additional, pointer + "/additionalProperties", issues);
        foreach (var list in new[] { "prefixItems", "oneOf", "anyOf", "allOf" })
        {
            if (schema.TryGetProperty(list, out var children) && children.ValueKind == JsonValueKind.Array)
            {
                var index = 0;
                foreach (var child in children.EnumerateArray())
                    WalkKeywords(child, $"{pointer}/{list}/{index++}", issues);
            }
        }
    }

    private static void WalkPatterns(JsonElement schema, string pointer, List<SchemaKeywordIssue> issues)
    {
        if (schema.ValueKind != JsonValueKind.Object) return;
        if (schema.TryGetProperty("pattern", out var pattern) && pattern.ValueKind == JsonValueKind.String && PatternRejected(pattern.GetString()!))
            issues.Add(new SchemaKeywordIssue("pattern", pointer + "/pattern"));
        foreach (var map in new[] { "properties", "$defs" })
        {
            if (schema.TryGetProperty(map, out var children) && children.ValueKind == JsonValueKind.Object)
                foreach (var child in children.EnumerateObject())
                    WalkPatterns(child.Value, $"{pointer}/{map}/{EscapePointer(child.Name)}", issues);
        }
        if (schema.TryGetProperty("items", out var items)) WalkPatterns(items, pointer + "/items", issues);
        if (schema.TryGetProperty("additionalProperties", out var additional)) WalkPatterns(additional, pointer + "/additionalProperties", issues);
        foreach (var list in new[] { "prefixItems", "oneOf", "anyOf", "allOf" })
        {
            if (schema.TryGetProperty(list, out var children) && children.ValueKind == JsonValueKind.Array)
            {
                var index = 0;
                foreach (var child in children.EnumerateArray())
                    WalkPatterns(child, $"{pointer}/{list}/{index++}", issues);
            }
        }
    }

    // ---- validation
    // ---------------------------------------------------------------------------------------------

    /// <summary>
    /// The violations for one instance, sorted and capped at 10. Empty when the value is valid.
    /// </summary>
    internal static List<string> Validate(JsonElement schema, JsonElement value)
    {
        var output = new List<Violation>();
        Check(schema, value, "", new Context(schema), output);
        return output
            .Select((violation, order) => (violation, order))
            .OrderBy(item => item.violation.Pointer, StringComparer.Ordinal)
            .ThenBy(item => Array.IndexOf(KeywordOrder, item.violation.Keyword))
            .ThenBy(item => item.order)
            .Take(MaxViolations)
            .Select(item => item.violation.Message)
            .ToList();
    }

    private sealed class Context(JsonElement root)
    {
        public JsonElement Root { get; } = root;
        public HashSet<string> Seen { get; init; } = new(StringComparer.Ordinal);
    }

    private static string At(string pointer) => pointer.Length == 0 ? "/" : pointer;

    private static bool IsInteger(double number) => double.IsFinite(number) && number == Math.Floor(number);

    private static string TypeName(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => "null",
        JsonValueKind.Array => "array",
        JsonValueKind.Object => "object",
        JsonValueKind.String => "string",
        JsonValueKind.True or JsonValueKind.False => "boolean",
        _ => IsInteger(value.GetDouble()) ? "integer" : "number",
    };

    private static bool MatchesType(JsonElement value, string expected)
    {
        var actual = TypeName(value);
        return actual == expected || (actual == "integer" && expected == "number");
    }

    private static string FormatTypeList(List<string> types) => types.Count switch
    {
        <= 1 => types.Count == 0 ? "" : types[0],
        2 => $"{types[0]} or {types[1]}",
        _ => $"{string.Join(", ", types.Take(types.Count - 1))} or {types[^1]}",
    };

    private static List<string>? TypeList(JsonElement schema)
    {
        if (!schema.TryGetProperty("type", out var type)) return null;
        if (type.ValueKind == JsonValueKind.String) return [type.GetString()!];
        if (type.ValueKind == JsonValueKind.Array && type.EnumerateArray().All(item => item.ValueKind == JsonValueKind.String))
            return type.EnumerateArray().Select(item => item.GetString()!).ToList();
        return null;
    }

    private static string NumberText(double number)
    {
        if (IsInteger(number) && Math.Abs(number) < 1e15) return ((long)number).ToString(CultureInfo.InvariantCulture);
        var text = number.ToString("R", CultureInfo.InvariantCulture);
        return Regex.Replace(text, @"E([+-])0*(\d)", m => "e" + m.Groups[1].Value + m.Groups[2].Value, RegexOptions.CultureInvariant);
    }

    // Compact JSON as JSON.stringify writes it: no spaces, numbers normalised, keys in order.
    private static string Compact(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Null or JsonValueKind.Undefined: return "null";
            case JsonValueKind.True: return "true";
            case JsonValueKind.False: return "false";
            case JsonValueKind.Number: return NumberText(value.GetDouble());
            case JsonValueKind.String: return JsonSerializer.Serialize(value.GetString(), CompactOptions);
            case JsonValueKind.Array:
                return "[" + string.Join(",", value.EnumerateArray().Select(Compact)) + "]";
            default:
                return "{" + string.Join(",", value.EnumerateObject().Select(p => JsonSerializer.Serialize(p.Name, CompactOptions) + ":" + Compact(p.Value))) + "}";
        }
    }

    private static string RenderValue(JsonElement value) => value.ValueKind == JsonValueKind.String ? value.GetString()! : Compact(value);

    private static int DecimalScale(double value)
    {
        var text = NumberText(value);
        var exponent = Regex.Match(text, @"e([+-]?\d+)$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        if (exponent.Success) return Math.Max(0, -int.Parse(exponent.Groups[1].Value, CultureInfo.InvariantCulture));
        var dot = text.IndexOf('.', StringComparison.Ordinal);
        return dot == -1 ? 0 : text.Length - dot - 1;
    }

    private static bool IsMultipleOf(double value, double divisor)
    {
        if (!double.IsFinite(value) || !double.IsFinite(divisor) || divisor == 0) return false;
        var scale = Math.Pow(10, Math.Max(DecimalScale(value), DecimalScale(divisor)));
        var scaledValue = Math.Round(value * scale, MidpointRounding.AwayFromZero);
        var scaledDivisor = Math.Round(divisor * scale, MidpointRounding.AwayFromZero);
        if (scaledDivisor == 0) return false;
        return scaledValue % scaledDivisor == 0;
    }

    private static bool RealDate(int year, int month, int day)
    {
        if (month < 1 || month > 12 || day < 1) return false;
        return day <= DateTime.DaysInMonth(Math.Max(year, 1), month) && year >= 1;
    }

    private static bool? FormatOk(string format, string value)
    {
        switch (format)
        {
            case "date":
                {
                    var m = DateText.Match(value);
                    return m.Success && RealDate(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture));
                }
            case "date-time":
                {
                    var m = DateTimeText.Match(value);
                    if (!m.Success) return false;
                    int G(int n) => int.Parse(m.Groups[n].Value, CultureInfo.InvariantCulture);
                    if (G(4) > 23 || G(5) > 59 || G(6) > 59) return false;
                    return RealDate(G(1), G(2), G(3));
                }
            case "email": return EmailText.IsMatch(value);
            case "uri": return UriText.IsMatch(value);
            case "uuid": return UuidText.IsMatch(value);
            default: return null;
        }
    }

    private static bool TryResolveRef(JsonElement root, string reference, out JsonElement target)
    {
        target = default;
        if (!reference.StartsWith("#/", StringComparison.Ordinal)) return false;
        var cursor = root;
        foreach (var raw in reference[2..].Split('/'))
        {
            var part = raw.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
            if (cursor.ValueKind != JsonValueKind.Object || !cursor.TryGetProperty(part, out cursor)) return false;
        }
        target = cursor;
        return true;
    }

    private static bool Number(JsonElement schema, string keyword, out double number)
    {
        number = 0;
        if (!schema.TryGetProperty(keyword, out var element) || element.ValueKind != JsonValueKind.Number) return false;
        number = element.GetDouble();
        return true;
    }

    private static void Check(JsonElement schema, JsonElement value, string pointer, Context ctx, List<Violation> output)
    {
        if (schema.ValueKind == JsonValueKind.True || schema.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return;
        if (schema.ValueKind == JsonValueKind.False)
        {
            output.Add(new Violation("booleanFalse", pointer, $"{At(pointer)} must not match"));
            return;
        }
        if (schema.ValueKind != JsonValueKind.Object) return;

        if (schema.TryGetProperty("$ref", out var reference) && reference.ValueKind == JsonValueKind.String)
        {
            var referenceText = reference.GetString()!;
            var key = referenceText + "@" + pointer;
            if (ctx.Seen.Contains(key)) return;
            if (!TryResolveRef(ctx.Root, referenceText, out var target))
            {
                output.Add(new Violation("refMissing", pointer, $"{At(pointer)} $ref {referenceText} is not defined"));
                return;
            }
            ctx.Seen.Add(key);
            Check(target, value, pointer, ctx, output);
            ctx.Seen.Remove(key);
            return;
        }

        var expected = TypeList(schema);
        if (expected is not null && !expected.Any(item => TypeNames.Contains(item) && MatchesType(value, item)))
        {
            output.Add(new Violation("type", pointer, $"{At(pointer)} must be {FormatTypeList(expected)}"));
            return;
        }

        if (schema.TryGetProperty("const", out var constant) && Compact(value) != Compact(constant))
            output.Add(new Violation("const", pointer, $"{At(pointer)} must be {RenderValue(constant)}"));
        if (schema.TryGetProperty("enum", out var options) && options.ValueKind == JsonValueKind.Array)
        {
            var actual = Compact(value);
            if (!options.EnumerateArray().Any(item => Compact(item) == actual))
            {
                var values = string.Join(", ", options.EnumerateArray().Select(RenderValue));
                output.Add(new Violation("enum", pointer, $"{At(pointer)} must be one of{(values.Length > 0 ? " " + values : "")}"));
            }
        }

        if (value.ValueKind == JsonValueKind.Number)
        {
            var number = value.GetDouble();
            if (Number(schema, "minimum", out var minimum) && number < minimum)
                output.Add(new Violation("minimum", pointer, $"{At(pointer)} must be >= {NumberText(minimum)}"));
            if (Number(schema, "exclusiveMinimum", out var exclusiveMinimum) && number <= exclusiveMinimum)
                output.Add(new Violation("exclusiveMinimum", pointer, $"{At(pointer)} must be > {NumberText(exclusiveMinimum)}"));
            if (Number(schema, "maximum", out var maximum) && number > maximum)
                output.Add(new Violation("maximum", pointer, $"{At(pointer)} must be <= {NumberText(maximum)}"));
            if (Number(schema, "exclusiveMaximum", out var exclusiveMaximum) && number >= exclusiveMaximum)
                output.Add(new Violation("exclusiveMaximum", pointer, $"{At(pointer)} must be < {NumberText(exclusiveMaximum)}"));
            if (Number(schema, "multipleOf", out var multiple) && !IsMultipleOf(number, multiple))
                output.Add(new Violation("multipleOf", pointer, $"{At(pointer)} must be a multiple of {NumberText(multiple)}"));
        }

        if (value.ValueKind == JsonValueKind.String)
        {
            var text = value.GetString()!;
            if (Number(schema, "minLength", out var minLength) && text.Length < minLength)
                output.Add(new Violation("minLength", pointer, $"{At(pointer)} must have length >= {NumberText(minLength)}"));
            if (Number(schema, "maxLength", out var maxLength) && text.Length > maxLength)
                output.Add(new Violation("maxLength", pointer, $"{At(pointer)} must have length <= {NumberText(maxLength)}"));
            if (schema.TryGetProperty("pattern", out var pattern) && pattern.ValueKind == JsonValueKind.String)
            {
                var patternText = pattern.GetString()!;
                if (text.Length > StringMatchMaxLength)
                    output.Add(new Violation("patternTooLongToCheck", pointer, $"{At(pointer)} must have length <= {StringMatchMaxLength} to check pattern"));
                else if (!PatternMatches(patternText, text))
                    output.Add(new Violation("pattern", pointer, $"{At(pointer)} must match {patternText}"));
            }
            if (schema.TryGetProperty("format", out var format) && format.ValueKind == JsonValueKind.String
                && FormatOk(format.GetString()!, text) == false)
                output.Add(new Violation("format", pointer, $"{At(pointer)} must be {format.GetString()}"));
        }

        if (value.ValueKind == JsonValueKind.Array)
        {
            var length = value.GetArrayLength();
            if (Number(schema, "minItems", out var minItems) && length < minItems)
                output.Add(new Violation("minItems", pointer, $"{At(pointer)} must have length >= {NumberText(minItems)}"));
            if (Number(schema, "maxItems", out var maxItems) && length > maxItems)
                output.Add(new Violation("maxItems", pointer, $"{At(pointer)} must have length <= {NumberText(maxItems)}"));
            if (schema.TryGetProperty("uniqueItems", out var unique) && unique.ValueKind == JsonValueKind.True)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                if (value.EnumerateArray().Any(item => !seen.Add(Compact(item))))
                    output.Add(new Violation("uniqueItems", pointer, $"{At(pointer)} must have unique items"));
            }
            var prefixCount = 0;
            if (schema.TryGetProperty("prefixItems", out var prefix) && prefix.ValueKind == JsonValueKind.Array)
            {
                var prefixSchemas = prefix.EnumerateArray().ToList();
                prefixCount = prefixSchemas.Count;
                var elements = value.EnumerateArray().ToList();
                for (var index = 0; index < prefixSchemas.Count && index < elements.Count; index++)
                    Check(prefixSchemas[index], elements[index], PointerOf(pointer, index.ToString(CultureInfo.InvariantCulture)), ctx, output);
            }
            if (schema.TryGetProperty("items", out var items))
            {
                var index = 0;
                foreach (var element in value.EnumerateArray())
                {
                    if (index >= prefixCount)
                        Check(items, element, PointerOf(pointer, index.ToString(CultureInfo.InvariantCulture)), ctx, output);
                    index++;
                }
            }
        }

        if (value.ValueKind == JsonValueKind.Object)
        {
            JsonElement properties = default;
            var hasProperties = schema.TryGetProperty("properties", out properties) && properties.ValueKind == JsonValueKind.Object;
            if (schema.TryGetProperty("required", out var required) && required.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in required.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String))
                {
                    var name = item.GetString()!;
                    if (!value.TryGetProperty(name, out _))
                        output.Add(new Violation("required", PointerOf(pointer, name), $"{PointerOf(pointer, name)} is required"));
                }
            }
            var hasAdditional = schema.TryGetProperty("additionalProperties", out var additional) && additional.ValueKind != JsonValueKind.Undefined;
            foreach (var member in value.EnumerateObject())
            {
                var childPointer = PointerOf(pointer, member.Name);
                if (hasProperties && properties.TryGetProperty(member.Name, out var propertySchema))
                    Check(propertySchema, member.Value, childPointer, ctx, output);
                else if (hasAdditional && additional.ValueKind == JsonValueKind.False)
                    output.Add(new Violation("additionalProperties", childPointer, $"{childPointer} is not allowed"));
                else if (hasAdditional)
                    Check(additional, member.Value, childPointer, ctx, output);
            }
        }

        if (schema.TryGetProperty("allOf", out var allOf) && allOf.ValueKind == JsonValueKind.Array)
            foreach (var child in allOf.EnumerateArray()) Check(child, value, pointer, ctx, output);
        if (schema.TryGetProperty("anyOf", out var anyOf) && anyOf.ValueKind == JsonValueKind.Array
            && !anyOf.EnumerateArray().Any(child => CheckQuiet(child, value, ctx)))
            output.Add(new Violation("anyOf", pointer, $"{At(pointer)} must match at least one schema"));
        if (schema.TryGetProperty("oneOf", out var oneOf) && oneOf.ValueKind == JsonValueKind.Array
            && oneOf.EnumerateArray().Count(child => CheckQuiet(child, value, ctx)) != 1)
            output.Add(new Violation("oneOf", pointer, $"{At(pointer)} must match exactly one schema"));
    }

    private static bool CheckQuiet(JsonElement schema, JsonElement value, Context ctx)
    {
        var local = new List<Violation>();
        Check(schema, value, "", new Context(ctx.Root) { Seen = new HashSet<string>(ctx.Seen, StringComparer.Ordinal) }, local);
        return local.Count == 0;
    }

    // A pattern that does not compile, or runs out of time, is not a match (fail closed).
    private static bool PatternMatches(string pattern, string text)
    {
        var regex = Compile(pattern);
        if (regex is null) return false;
        try { return regex.IsMatch(text); }
        catch (RegexMatchTimeoutException) { return false; }
    }
}
