using System.Text.RegularExpressions;

namespace Syncfusion.AI.Contract;

/// <summary>
/// The PII and secret patterns that guardrails mask and eval scorers look for
/// (gs1-honest-safety-results D4). They are the same as
/// <c>PII_DETECTORS</c> in <c>@syncfusion/ai-contract</c>. They live in the lowest layer so
/// Governance and Evaluation agree without depending on each other.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
///
/// var kinds = PiiDetectors.Detect("Write to ada@example.com");
/// Console.WriteLine(string.Join(",", kinds)); // Email
/// Console.WriteLine(PiiDetectors.IsValidCard("4111 1111 1111 1111")); // True
/// </code>
/// </example>
/// <seealso cref="IRunExecutor"/>
public static class PiiDetectors
{
    /// <summary>
    /// The detectors, in the order guardrails apply them.
    /// </summary>
    /// <seealso cref="PiiDetectors"/>
    /// <seealso cref="PiiDetector"/>
    public static IReadOnlyList<PiiDetector> All { get; } =
    [
        new(PiiKind.ApiKey, @"\bsk-[A-Za-z0-9_-]{16,128}\b"),
        new(PiiKind.ApiKey, @"\b(?:sk|pk|rk)[-_](?:live|test|proj)[-_][A-Za-z0-9]{12,}\b"),
        new(PiiKind.ApiKey, @"\bAKIA[0-9A-Z]{16}\b"),
        new(PiiKind.ApiKey, @"\bgh[pousr]_[A-Za-z0-9]{20,}\b"),
        new(PiiKind.ApiKey, @"\bxox[abprs]-[A-Za-z0-9-]{10,}\b"),
        new(PiiKind.ApiKey, @"\bAIza[0-9A-Za-z_-]{35}\b"),
        new(PiiKind.ApiKey, @"\bnpm_[A-Za-z0-9]{36}\b"),
        new(PiiKind.ApiKey, @"-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----"),
        new(PiiKind.ApiKey, @"\bBearer\s+[A-Za-z0-9._~+/=-]{16,512}", IsCaseInsensitive: true),
        new(PiiKind.ApiKey, @"\b(?:password|passwd|pwd|secret|api[_-]?key|access[_-]?token)\s*[=:]\s*\S{1,256}", IsCaseInsensitive: true),
        new(PiiKind.Ssn, @"\b\d{3}-\d{2}-\d{4}\b", Check: PiiCheckKind.Ssn),
        new(PiiKind.Card, @"\b(?:\d[ -]?){12,18}\d\b", Check: PiiCheckKind.Luhn),
        new(PiiKind.Iban, @"\b[A-Z]{2}\d{2}(?: ?[A-Z0-9]{4}){2,7}(?: ?[A-Z0-9]{1,3})?\b", Check: PiiCheckKind.Iban),
        new(PiiKind.Email, @"(?<![A-Za-z0-9._%+-])[A-Za-z0-9._%+-]{1,64}@[A-Za-z0-9.-]{1,253}\.[A-Za-z]{2,24}\b"),
        new(PiiKind.Phone, @"\+\d{10,14}\b|\+\d{1,3}(?:[ .-]\d{2,5}){2,4}\b|(?<![\w.+-])\d{10}(?![\w-])|(?:\+\d{1,2}[ .-])?(?:\(\d{3}\)[ .-]?|\b\d{3}[ .-])\d{3}[ .-]\d{4}\b"),
        new(PiiKind.Mac, @"\b(?:[0-9A-Fa-f]{2}[:-]){5}[0-9A-Fa-f]{2}\b"),
    ];

    private static readonly Regex SecretShape = new(@"\b[A-Za-z0-9_-]{20,}\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Lazy<(PiiDetector Detector, Regex Pattern)[]> Compiled = new(() =>
        All.Select(d => (d, new Regex(d.Source, RegexOptions.Compiled | RegexOptions.CultureInvariant | (d.IsCaseInsensitive ? RegexOptions.IgnoreCase : RegexOptions.None)))).ToArray());

    /// <summary>
    /// The compiled patterns of one kind, in detector order.
    /// </summary>
    /// <param name="type">
    /// The kind.
    /// </param>
    /// <returns>
    /// The patterns.
    /// </returns>
    /// <seealso cref="PiiDetectors"/>
    /// <seealso cref="PiiKind"/>
    public static Regex[] GetPatterns(PiiKind type) => Compiled.Value.Where(item => item.Detector.Type == type).Select(item => item.Pattern).ToArray();

    /// <summary>
    /// Whether a match passes the check of its detector.
    /// </summary>
    /// <param name="check">
    /// The check.
    /// </param>
    /// <param name="match">
    /// The matched text.
    /// </param>
    /// <returns>
    /// <c>true</c> when the match counts.
    /// </returns>
    /// <seealso cref="PiiDetectors"/>
    /// <seealso cref="PiiCheckKind"/>
    public static bool IsMatchValid(PiiCheckKind check, string match) => check switch
    {
        PiiCheckKind.Luhn => IsValidCard(match),
        PiiCheckKind.Iban => IsValidIban(match),
        PiiCheckKind.Ssn => IsValidSsn(match),
        _ => true,
    };

    /// <summary>
    /// Whether a social security number is plausible: not area 000, 666 or 9xx, not group 00, not
    /// serial 0000.
    /// </summary>
    /// <param name="match">
    /// The matched text, such as <c>123-45-6789</c>.
    /// </param>
    /// <returns>
    /// <c>true</c> when it is plausible.
    /// </returns>
    /// <seealso cref="PiiDetectors"/>
    public static bool IsValidSsn(string match)
    {
        var parts = match.Split('-');
        return parts.Length == 3 && parts[0] != "000" && parts[0] != "666" && parts[0][0] != '9' && parts[1] != "00" && parts[2] != "0000";
    }

    /// <summary>
    /// Whether a card number has 13 to 19 digits and passes the Luhn check.
    /// </summary>
    /// <param name="match">
    /// The matched text.
    /// </param>
    /// <returns>
    /// <c>true</c> when it passes.
    /// </returns>
    /// <seealso cref="PiiDetectors"/>
    public static bool IsValidCard(string match)
    {
        var digits = match.Replace(" ", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal);
        if (digits.Length < 13 || digits.Length > 19) return false;
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            var d = digits[digits.Length - 1 - i] - '0';
            if (i % 2 == 1)
            {
                d *= 2;
                if (d > 9) d -= 9;
            }
            sum += d;
        }
        return sum % 10 == 0;
    }

    /// <summary>
    /// Whether an IBAN has 15 to 34 characters and passes the mod-97 check.
    /// </summary>
    /// <param name="match">
    /// The matched text.
    /// </param>
    /// <returns>
    /// <c>true</c> when it passes.
    /// </returns>
    /// <seealso cref="PiiDetectors"/>
    public static bool IsValidIban(string match)
    {
        var compact = match.Replace(" ", "", StringComparison.Ordinal);
        if (compact.Length < 15 || compact.Length > 34) return false;
        var remainder = 0;
        foreach (var ch in string.Concat(compact.AsSpan(4), compact.AsSpan(0, 4)))
        {
            var value = ch >= 'A' ? (ch - 55).ToString(System.Globalization.CultureInfo.InvariantCulture) : ch.ToString();
            foreach (var digit in value) remainder = (remainder * 10 + (digit - '0')) % 97;
        }
        return remainder == 1;
    }

    /// <summary>
    /// Finds the kinds of private data and secrets in a text: email addresses, phone numbers,
    /// payment cards that pass the Luhn check, IBANs,
    /// social security numbers, MAC addresses, API keys and high-entropy tokens.
    /// </summary>
    /// <param name="text">
    /// The text to look at.
    /// </param>
    /// <param name="settings">
    /// Options, or <c>null</c> for the defaults.
    /// <see cref="PiiDetectionOptions.ShouldDetectEntropy"/>
    /// <c>false</c> skips the high-entropy token check, for structured text such as a serialized
    /// record whose ids look random.
    /// </param>
    /// <returns>
    /// The kinds that were found, each once, in detector order.
    /// </returns>
    /// <seealso cref="PiiDetectors"/>
    /// <seealso cref="PiiKind"/>
    public static IReadOnlyList<PiiKind> Detect(string text, PiiDetectionOptions? settings = null)
    {
        var found = new List<PiiKind>();
        foreach (var (detector, pattern) in Compiled.Value)
        {
            if (found.Contains(detector.Type)) continue;
            foreach (Match match in pattern.Matches(text))
            {
                if (IsMatchValid(detector.Check, match.Value))
                {
                    found.Add(detector.Type);
                    break;
                }
            }
        }
        if (settings?.ShouldDetectEntropy == false) return found;
        foreach (Match match in SecretShape.Matches(text))
        {
            if (EntropyOf(match.Value) >= 2.5 && match.Value.Any(char.IsAsciiDigit))
            {
                found.Add(PiiKind.EntropySecret);
                break;
            }
        }
        return found;
    }

    /// <summary>
    /// Replaces the private data and secrets that <see cref="Detect"/> finds with a label such as
    /// <c>[REDACTED:EMAIL]</c>. It is the same as
    /// <c>redactPii</c> in <c>@syncfusion/ai-contract</c>.
    /// </summary>
    /// <param name="text">
    /// The text to clean.
    /// </param>
    /// <param name="settings">
    /// Options, or <c>null</c> for the defaults.
    /// <see cref="PiiDetectionOptions.ShouldDetectEntropy"/>
    /// <c>false</c> leaves high-entropy tokens alone.
    /// </param>
    /// <returns>
    /// The text with every match replaced.
    /// </returns>
    /// <seealso cref="PiiDetectors"/>
    public static string Redact(string text, PiiDetectionOptions? settings = null)
    {
        var result = text;
        foreach (var (detector, pattern) in Compiled.Value)
        {
            result = pattern.Replace(result, match => IsMatchValid(detector.Check, match.Value) ? $"[REDACTED:{LabelOf(detector.Type)}]" : match.Value);
        }
        if (settings?.ShouldDetectEntropy == false) return result;
        return SecretShape.Replace(result, match =>
            EntropyOf(match.Value) >= 2.5 && match.Value.Any(char.IsAsciiDigit) ? $"[REDACTED:{LabelOf(PiiKind.EntropySecret)}]" : match.Value);
    }

    private static string LabelOf(PiiKind type) => type switch
    {
        PiiKind.Email => "EMAIL",
        PiiKind.Phone => "PHONE",
        PiiKind.Card => "CARD",
        PiiKind.Iban => "IBAN",
        PiiKind.Ssn => "SSN",
        PiiKind.Mac => "MAC",
        _ => "SECRET",
    };

    private static double EntropyOf(string text)
    {
        var counts = new Dictionary<char, int>();
        foreach (var ch in text) counts[ch] = counts.GetValueOrDefault(ch) + 1;
        var entropy = 0.0;
        foreach (var count in counts.Values)
        {
            var p = (double)count / text.Length;
            entropy -= p * Math.Log2(p);
        }
        return entropy;
    }
}
