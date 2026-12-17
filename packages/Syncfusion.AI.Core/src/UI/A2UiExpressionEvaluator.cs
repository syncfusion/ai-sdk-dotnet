using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;


namespace Syncfusion.AI.Core;

/// <summary>
/// Evaluates A2UI v0.9 ${...} expressions with MAX_EXPR_DEPTH = 10, prototype-pollution key
/// guard,
/// RFC 6901 JSON Pointer resolver (~1 -> /, ~0 -> ~), and 25 built-in functions.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Core;
/// using System.Text.Json.Nodes;
///
/// var data = JsonNode.Parse("""{"user":{"name":"Ada"}}""");
/// Console.WriteLine(A2UiExpressionEvaluator.ResolveJsonPointer(data, "/user/name")); // Ada
/// var text = A2UiExpressionEvaluator.Interpolate("Hello ${/user/name}!", data);
/// Console.WriteLine(text); // Hello Ada!
/// </code>
/// </example>
/// <seealso cref="A2UiTokenMapper"/>
public static class A2UiExpressionEvaluator
{
    /// <summary>
    /// The most levels of nested expressions that are allowed: 10.
    /// </summary>
    /// <seealso cref="A2UiExpressionEvaluator"/>
    public const int MaxExpressionDepth = 10;

    private static readonly HashSet<string> BlockedPointerSegments = new(StringComparer.OrdinalIgnoreCase)
    {
        "__proto__", "constructor", "prototype"
    };

    private static readonly Regex InterpolationRegex = new(@"\$\{([^}]+)\}", RegexOptions.Compiled);
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    /// <summary>
    /// Reads a value from a JSON document with a JSON Pointer (RFC 6901).
    /// </summary>
    /// <param name="root">
    /// The document.
    /// </param>
    /// <param name="pointer">
    /// The pointer. <c>~1</c> means <c>/</c> and <c>~0</c> means <c>~</c>.
    /// </param>
    /// <param name="relativeContext">
    /// A node that relative pointers start from, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The value, or <c>null</c> if the path does not exist.
    /// </returns>
    /// <seealso cref="A2UiExpressionEvaluator"/>
    public static object? ResolveJsonPointer(JsonNode? root, string pointer, JsonNode? relativeContext = null)
    {
        if (string.IsNullOrEmpty(pointer) || pointer == "/")
            return root;

        JsonNode? current = pointer.StartsWith("./", StringComparison.Ordinal)
            ? (relativeContext ?? root)
            : root;

        var trimmed = pointer.StartsWith("./", StringComparison.Ordinal)
            ? pointer[2..]
            : pointer.TrimStart('/');

        foreach (var rawSegment in trimmed.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            var segment = rawSegment.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
            if (BlockedPointerSegments.Contains(segment))
                throw new InvalidOperationException($"Blocked prototype-pollution pointer segment '{segment}'.");

            if (current is JsonObject obj)
            {
                if (!obj.TryGetPropertyValue(segment, out current))
                    return null;
            }
            else if (current is JsonArray arr && int.TryParse(segment, NumberStyles.Integer, CultureInfo.InvariantCulture, out var idx))
            {
                if (idx < 0 || idx >= arr.Count) return null;
                current = arr[idx];
            }
            else
            {
                return null;
            }
        }

        return current switch
        {
            null => null,
            JsonValue val when val.TryGetValue<string>(out var s) => s,
            JsonValue val when val.TryGetValue<double>(out var d) => d,
            JsonValue val when val.TryGetValue<bool>(out var b) => b,
            _ => current.ToJsonString()
        };
    }

    /// <summary>
    /// Replaces each <c>${...}</c> in a text with its value.
    /// </summary>
    /// <param name="template">
    /// The text.
    /// </param>
    /// <param name="dataModel">
    /// The data that expressions read from.
    /// </param>
    /// <param name="depth">
    /// The current nesting level. Leave at the default.
    /// </param>
    /// <returns>
    /// The text with the values filled in.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The expressions are nested deeper than <see cref="MaxExpressionDepth"/>.
    /// </exception>
    /// <seealso cref="A2UiExpressionEvaluator"/>
    public static string Interpolate(string template, JsonNode? dataModel, int depth = 0)
    {
        if (string.IsNullOrEmpty(template)) return "";
        if (depth > MaxExpressionDepth)
            throw new InvalidOperationException($"Maximum expression depth ({MaxExpressionDepth}) exceeded.");

        return InterpolationRegex.Replace(template, m =>
        {
            var expr = m.Groups[1].Value.Trim();
            var val = EvaluateExpression(expr, dataModel, depth + 1);
            return Convert.ToString(val, CultureInfo.InvariantCulture) ?? "";
        });
    }

    /// <summary>
    /// Calculates one expression.
    /// </summary>
    /// <param name="expr">
    /// The expression, without <c>${</c> and <c>}</c>.
    /// </param>
    /// <param name="dataModel">
    /// The data that the expression reads from.
    /// </param>
    /// <param name="depth">
    /// The current nesting level. Leave at the default.
    /// </param>
    /// <returns>
    /// The value.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The expression is nested deeper than <see cref="MaxExpressionDepth"/>.
    /// </exception>
    /// <seealso cref="A2UiExpressionEvaluator"/>
    public static object? EvaluateExpression(string expr, JsonNode? dataModel, int depth = 0)
    {
        if (depth > MaxExpressionDepth)
            throw new InvalidOperationException($"Maximum expression depth ({MaxExpressionDepth}) exceeded.");

        var trimmed = (expr ?? "").Trim();
        if (trimmed.StartsWith('/') || trimmed.StartsWith("./", StringComparison.Ordinal))
            return ResolveJsonPointer(dataModel, trimmed);

        var openParen = trimmed.IndexOf('(');
        if (openParen > 0 && trimmed.EndsWith(')'))
        {
            var fnName = trimmed[..openParen].Trim();
            var argsRaw = trimmed[(openParen + 1)..^1];
            var args = SplitArguments(argsRaw)
                .Select(a => EvaluateArgument(a, dataModel, depth + 1))
                .ToArray();
            return InvokeFunction(fnName, args);
        }

        return EvaluateArgument(trimmed, dataModel, depth);
    }

    // The `regex` function runs a pattern that the agent wrote against text that the user typed.
    // The same patterns are
    // refused as in TypeScript, which cannot stop a running regular expression, so both runtimes
    // give the same answer.
    // shortcut: refuses nested quantifiers and any alternation in a pattern with a quantified group
    // (so "((a|aa))+" too),
    // and caps pattern and text length; the one-second
    // timeout covers the patterns that are slow only on long text. Patterns are not cached, since
    // the agent can send any number.
    private const int A2UiRegexMaxInput = 1024;
    private static readonly Regex QuantifiedGroup = new(@"\)[*+{]", RegexOptions.CultureInvariant);

    private static bool A2UiRegexTest(string pattern, string input)
    {
        if (input.Length > A2UiRegexMaxInput || pattern.Length > ToolInputSchema.PatternMaxLength
            || (pattern.Contains('|', StringComparison.Ordinal) && QuantifiedGroup.IsMatch(pattern)) || ToolInputSchema.HasNestedQuantifier(pattern))
            return false;
        try { return new Regex(ToolInputSchema.ToEcmaScript(pattern), RegexOptions.ECMAScript, ToolInputSchema.MatchTimeout).IsMatch(input); }
        catch (ArgumentException) { return false; }
        catch (RegexMatchTimeoutException) { return false; }
    }

    /// <summary>
    /// Calls one of the built-in functions.
    /// </summary>
    /// <param name="name">
    /// The function name.
    /// </param>
    /// <param name="args">
    /// The arguments.
    /// </param>
    /// <returns>
    /// The result.
    /// </returns>
    /// <seealso cref="A2UiExpressionEvaluator"/>
    public static object? InvokeFunction(string name, params object?[] args)
    {
        var s0 = args.Length > 0 ? Convert.ToString(args[0], CultureInfo.InvariantCulture) ?? "" : "";
        var s1 = args.Length > 1 ? Convert.ToString(args[1], CultureInfo.InvariantCulture) ?? "" : "";

        return name switch
        {
            "required" => !string.IsNullOrWhiteSpace(s0),
            "regex" => A2UiRegexTest(s1, s0),
            "length" => args.Length switch
            {
                1 => s0.Length,
                2 => s0.Length >= ToDouble(args[1]),
                _ => s0.Length >= ToDouble(args[1]) && s0.Length <= ToDouble(args[2])
            },
            "numeric" => double.TryParse(s0, NumberStyles.Any, CultureInfo.InvariantCulture, out var num) &&
                         (args.Length < 2 || num >= ToDouble(args[1])) &&
                         (args.Length < 3 || num <= ToDouble(args[2])),
            "email" => EmailRegex.IsMatch(s0),
            "formatString" => string.Format(CultureInfo.InvariantCulture, s0, args.Skip(1).ToArray()),
            "formatNumber" => ToDouble(args.ElementAtOrDefault(0)).ToString("N2", CultureInfo.InvariantCulture),
            "formatCurrency" => $"{(args.Length > 1 && !string.IsNullOrWhiteSpace(s1) ? s1 : "$")}{ToDouble(args.ElementAtOrDefault(0)).ToString("N2", CultureInfo.InvariantCulture)}",
            "formatDate" => DateTimeOffset.TryParse(s0, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt)
                ? dt.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : s0,
            "pluralize" => Math.Abs(ToDouble(args.ElementAtOrDefault(0)) - 1.0) < 1e-9
                ? s1
                : (args.Length > 2 ? Convert.ToString(args[2], CultureInfo.InvariantCulture) ?? $"{s1}s" : $"{s1}s"),
            "openUrl" => ValidateOpenUrlScheme(s0),
            "and" => args.All(ToBool),
            "or" => args.Any(ToBool),
            "not" => !ToBool(args.ElementAtOrDefault(0)),
            "eq" or "equals" => string.Equals(s0, s1, StringComparison.Ordinal),
            "neq" or "notEquals" => !string.Equals(s0, s1, StringComparison.Ordinal),
            "gt" or "greaterThan" => ToDouble(args.ElementAtOrDefault(0)) > ToDouble(args.ElementAtOrDefault(1)),
            "lt" or "lessThan" => ToDouble(args.ElementAtOrDefault(0)) < ToDouble(args.ElementAtOrDefault(1)),
            "gte" or "greaterThanOrEqual" => ToDouble(args.ElementAtOrDefault(0)) >= ToDouble(args.ElementAtOrDefault(1)),
            "lte" or "lessThanOrEqual" => ToDouble(args.ElementAtOrDefault(0)) <= ToDouble(args.ElementAtOrDefault(1)),
            "add" => ToDouble(args.ElementAtOrDefault(0)) + ToDouble(args.ElementAtOrDefault(1)),
            "subtract" => ToDouble(args.ElementAtOrDefault(0)) - ToDouble(args.ElementAtOrDefault(1)),
            "multiply" => ToDouble(args.ElementAtOrDefault(0)) * ToDouble(args.ElementAtOrDefault(1)),
            "divide" => Math.Abs(ToDouble(args.ElementAtOrDefault(1))) < 1e-12
                ? 0.0
                : ToDouble(args.ElementAtOrDefault(0)) / ToDouble(args.ElementAtOrDefault(1)),
            "contains" => s0.Contains(s1, StringComparison.Ordinal),
            "startsWith" => s0.StartsWith(s1, StringComparison.Ordinal),
            "endsWith" => s0.EndsWith(s1, StringComparison.Ordinal),
            "upper" => s0.ToUpperInvariant(),
            "lower" => s0.ToLowerInvariant(),
            _ => throw new InvalidOperationException($"Unknown A2UI function '{name}'.")
        };
    }

    private static string ValidateOpenUrlScheme(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            (uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) ||
             uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase) ||
             uri.Scheme.Equals("mailto", StringComparison.OrdinalIgnoreCase)))
        {
            return url;
        }
        throw new InvalidOperationException($"Disallowed URL scheme in openUrl: '{url}'.");
    }

    private static List<string> SplitArguments(string raw)
    {
        var list = new List<string>();
        if (string.IsNullOrWhiteSpace(raw)) return list;
        var depth = 0;
        var inQuote = '\0';
        var start = 0;
        for (var i = 0; i < raw.Length; i++)
        {
            var c = raw[i];
            if (inQuote != '\0')
            {
                if (c == inQuote && (i == 0 || raw[i - 1] != '\\')) inQuote = '\0';
                continue;
            }
            if (c is '\'' or '"') inQuote = c;
            else if (c == '(') depth++;
            else if (c == ')') depth--;
            else if (c == ',' && depth == 0)
            {
                list.Add(raw[start..i].Trim());
                start = i + 1;
            }
        }
        list.Add(raw[start..].Trim());
        return list;
    }

    private static object? EvaluateArgument(string arg, JsonNode? dataModel, int depth)
    {
        if (string.IsNullOrEmpty(arg)) return "";
        if ((arg.StartsWith('\'') && arg.EndsWith('\'')) || (arg.StartsWith('"') && arg.EndsWith('"')))
            return arg[1..^1];
        if (bool.TryParse(arg, out var b)) return b;
        if (double.TryParse(arg, NumberStyles.Any, CultureInfo.InvariantCulture, out var d)) return d;
        if (arg.StartsWith('/') || arg.StartsWith("./", StringComparison.Ordinal) || arg.Contains('('))
            return EvaluateExpression(arg, dataModel, depth);
        return arg;
    }

    private static double ToDouble(object? v) =>
        v is double d ? d : double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out var p) ? p : 0.0;

    private static bool ToBool(object? v) =>
        v is bool b ? b : !string.IsNullOrWhiteSpace(Convert.ToString(v, CultureInfo.InvariantCulture)) &&
                          !string.Equals(Convert.ToString(v, CultureInfo.InvariantCulture), "false", StringComparison.OrdinalIgnoreCase) &&
                          !string.Equals(Convert.ToString(v, CultureInfo.InvariantCulture), "0", StringComparison.OrdinalIgnoreCase);
}
