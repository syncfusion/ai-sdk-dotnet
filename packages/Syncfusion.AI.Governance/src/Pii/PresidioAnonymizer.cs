using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Finds personal data in text, such as card numbers, and removes or masks it.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Governance;
///
/// var entities = PresidioAnonymizer.DetectEntities("Mail ada@example.com today.");
/// Console.WriteLine($"{entities.Count} {entities[0].EntityType}"); // 1 EMAIL_ADDRESS
/// Console.WriteLine(PresidioAnonymizer.MaskKeepLast4("4111111111111111")); // ************1111
/// </code>
/// </example>
/// <seealso cref="GuardrailStreamScanner"/>
public static class PresidioAnonymizer
{
    /// <summary>
    /// The default score for a prompt injection: 0.75.
    /// </summary>
    /// <seealso cref="PresidioAnonymizer"/>
    public const double DefaultInjectionThreshold = 0.75;
    /// <summary>
    /// The default score for a jailbreak: 0.75.
    /// </summary>
    /// <seealso cref="PresidioAnonymizer"/>
    public const double DefaultJailbreakThreshold = 0.75;
    /// <summary>
    /// The default score for toxic text: 0.70.
    /// </summary>
    /// <seealso cref="PresidioAnonymizer"/>
    public const double DefaultToxicityThreshold = 0.70;
    /// <summary>
    /// The default confidence for personal data: 0.60.
    /// </summary>
    /// <seealso cref="PresidioAnonymizer"/>
    public const double DefaultPiiConfidenceThreshold = 0.60;
    /// <summary>
    /// The default similarity for leaked system text: 0.85.
    /// </summary>
    /// <seealso cref="PresidioAnonymizer"/>
    public const double DefaultLeakageSimilarityThreshold = 0.85;

    /// <summary>
    /// Maps the names of other detectors' entity types to the SDK's names.
    /// </summary>
    /// <seealso cref="PresidioAnonymizer"/>
    public static readonly IReadOnlyDictionary<string, string> EntityTypeMapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["EMAIL"] = "EMAIL_ADDRESS",
        ["EMAIL_ADDRESS"] = "EMAIL_ADDRESS",
        ["PHONE"] = "PHONE_NUMBER",
        ["PHONE_NUMBER"] = "PHONE_NUMBER",
        ["CREDIT_CARD"] = "CREDIT_CARD",
        ["SSN"] = "US_SSN",
        ["US_SSN"] = "US_SSN",
        ["IBAN"] = "IBAN_CODE",
        ["IBAN_CODE"] = "IBAN_CODE",
        ["IP_ADDRESS"] = "IP_ADDRESS",
        ["MAC"] = "MAC_ADDRESS",
        ["MAC_ADDRESS"] = "MAC_ADDRESS",
        ["NATIONAL_ID"] = "UK_NIN",
        ["UK_NIN"] = "UK_NIN",
        ["SECRET_TOKEN"] = "SECRET_TOKEN",
        ["PERSON"] = "PERSON",
        ["LOCATION"] = "LOCATION",
        ["URL"] = "URL",
        ["MEDICAL_LICENSE"] = "MEDICAL_LICENSE",
        ["US_PASSPORT"] = "US_PASSPORT",
        ["US_DRIVER_LICENSE"] = "US_DRIVER_LICENSE",
        ["CRYPTO"] = "CRYPTO",
    };

    private static readonly Regex EmailPattern = new(@"\b[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex PhonePattern = new(@"(?<![A-Za-z0-9])(\+?\d{1,3}[\s\-.]?)?(\(?\d{2,4}\)?[\s\-.]?){2,4}\d{2,4}(?![A-Za-z0-9])", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex SsnPattern = new(@"\b(?!000|666|9\d{2})\d{3}[\s\-.](?!00)\d{2}[\s\-.](?!0000)\d{4}\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex NinPattern = new(@"\b[A-CEGHJ-PR-TW-Z]{2}\d{6}[A-D]\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex CreditCardPattern = new(@"\b(?:\d[\s\-]?){12,18}\d\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex IbanPattern = new(@"\b[A-Z]{2}\d{2}(?: ?[A-Z0-9]{4}){2,7}(?: ?[A-Z0-9]{1,3})?\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex MacAddressPattern = new(@"\b(?:[0-9A-Fa-f]{2}[:-]){5}[0-9A-Fa-f]{2}\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex SecretShapePattern = new(@"\b[A-Za-z0-9_\-]{20,}\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Converts an entity type name to the SDK's name.
    /// </summary>
    /// <param name="entityType">
    /// The name.
    /// </param>
    /// <returns>
    /// The SDK's name.
    /// </returns>
    /// <seealso cref="PresidioAnonymizer"/>
    public static string MapEntityType(string entityType) =>
        EntityTypeMapping.TryGetValue(entityType ?? string.Empty, out var mapped)
            ? mapped
            : (entityType ?? "UNKNOWN").ToUpperInvariant();

    /// <summary>
    /// Hides all but the last four characters of a value.
    /// </summary>
    /// <param name="value">
    /// The value, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The masked value.
    /// </returns>
    /// <seealso cref="PresidioAnonymizer"/>
    public static string MaskKeepLast4(string? value)
    {
        var text = value ?? string.Empty;
        var alnumCount = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsLetterOrDigit(text[i])) alnumCount++;
        }
        if (alnumCount <= 4)
            return new string('*', text.Length);

        var seen = 0;
        var sb = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (!char.IsLetterOrDigit(ch))
            {
                sb.Append(ch);
            }
            else
            {
                seen++;
                sb.Append((alnumCount - seen) < 4 ? ch : '*');
            }
        }
        return sb.ToString();
    }

    /// <summary>
    /// Creates a stable hash of a value, so the same value gets the same token.
    /// </summary>
    /// <param name="entityType">
    /// The kind of data.
    /// </param>
    /// <param name="value">
    /// The value, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The hash text.
    /// </returns>
    /// <seealso cref="PresidioAnonymizer"/>
    internal static string HashEntity(string entityType, string? value)
    {
        var mapped = MapEntityType(entityType);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value ?? string.Empty));
        var hex10 = Convert.ToHexString(bytes).ToLowerInvariant()[..10];
        return $"<{mapped}:{hex10}>";
    }

    /// <summary>
    /// Measures how random a text is. High values can show a secret key.
    /// </summary>
    /// <param name="text">
    /// The text, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The Shannon entropy in bits per character.
    /// </returns>
    /// <seealso cref="PresidioAnonymizer"/>
    internal static double CalculateShannonEntropy(string? text)
    {
        if (string.IsNullOrEmpty(text)) return 0.0;
        Span<int> counts = stackalloc int[128];
        var distinct = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            var bucket = c < 128 ? c : 0;
            if (counts[bucket] == 0) distinct++;
            counts[bucket]++;
        }
        if (distinct == 0) return 0.0;
        var total = (double)text.Length;
        var entropy = 0.0;
        for (var i = 0; i < counts.Length; i++)
        {
            if (counts[i] == 0) continue;
            var p = counts[i] / total;
            entropy -= p * Math.Log(p, 2);
        }
        return entropy;
    }

    /// <summary>
    /// Checks a number with the Luhn check, which card numbers must pass.
    /// </summary>
    /// <param name="candidate">
    /// The number as text, or <c>null</c>.
    /// </param>
    /// <returns>
    /// <c>true</c> if the number passes.
    /// </returns>
    /// <seealso cref="PresidioAnonymizer"/>
    public static bool IsLuhnValid(string? candidate)
    {
        if (string.IsNullOrEmpty(candidate)) return false;
        Span<int> digits = stackalloc int[19];
        var n = 0;
        for (var i = 0; i < candidate.Length; i++)
        {
            var c = candidate[i];
            if (c is >= '0' and <= '9')
            {
                if (n >= digits.Length) return false;
                digits[n++] = c - '0';
            }
        }
        if (n is < 13 or > 19) return false;

        var sum = 0;
        var alt = false;
        for (var i = n - 1; i >= 0; i--)
        {
            var d = digits[i];
            if (alt)
            {
                d *= 2;
                if (d > 9) d -= 9;
            }
            sum += d;
            alt = !alt;
        }
        return sum % 10 == 0;
    }

    /// <summary>
    /// Resolves overlapping matches, so each character belongs to one match.
    /// </summary>
    /// <param name="spans">
    /// The matches.
    /// </param>
    /// <returns>
    /// The matches without overlap.
    /// </returns>
    /// <seealso cref="PresidioAnonymizer"/>
    /// <seealso cref="PresidioEntitySpan"/>
    internal static IReadOnlyList<PresidioEntitySpan> ResolveOverlaps(IEnumerable<PresidioEntitySpan> spans)
    {
        ArgumentNullException.ThrowIfNull(spans);
        var sorted = spans
            .OrderBy(s => s.Start)
            .ThenByDescending(s => s.End - s.Start)
            .ThenByDescending(s => s.Score)
            .ToList();

        var resolved = new List<PresidioEntitySpan>();
        var lastEnd = -1;
        foreach (var span in sorted)
        {
            if (span.Start < lastEnd) continue;
            resolved.Add(span with { EntityType = MapEntityType(span.EntityType) });
            lastEnd = span.End;
        }
        return resolved;
    }

    /// <summary>
    /// Finds personal data in a text.
    /// </summary>
    /// <param name="text">
    /// The text, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The matches.
    /// </returns>
    /// <seealso cref="PresidioAnonymizer"/>
    /// <seealso cref="PresidioEntitySpan"/>
    public static IReadOnlyList<PresidioEntitySpan> DetectEntities(string? text)
    {
        var input = text ?? string.Empty;
        if (input.Length == 0) return [];
        var raw = new List<PresidioEntitySpan>();

        foreach (Match m in EmailPattern.Matches(input))
            raw.Add(new PresidioEntitySpan(m.Index, m.Index + m.Length, "EMAIL_ADDRESS", 0.95, m.Value));

        foreach (Match m in SsnPattern.Matches(input))
            raw.Add(new PresidioEntitySpan(m.Index, m.Index + m.Length, "US_SSN", 0.95, m.Value));

        foreach (Match m in NinPattern.Matches(input))
            raw.Add(new PresidioEntitySpan(m.Index, m.Index + m.Length, "UK_NIN", 0.90, m.Value));

        foreach (Match m in CreditCardPattern.Matches(input))
        {
            if (IsLuhnValid(m.Value))
                raw.Add(new PresidioEntitySpan(m.Index, m.Index + m.Length, "CREDIT_CARD", 0.95, m.Value));
        }

        foreach (Match m in IbanPattern.Matches(input))
        {
            if (ValidIbanMod97(m.Value))
                raw.Add(new PresidioEntitySpan(m.Index, m.Index + m.Length, "IBAN_CODE", 0.90, m.Value));
        }

        foreach (Match m in MacAddressPattern.Matches(input))
            raw.Add(new PresidioEntitySpan(m.Index, m.Index + m.Length, "MAC_ADDRESS", 0.90, m.Value));

        AddPhoneEntities(input, raw);
        AddSecretEntities(input, raw);

        return ResolveOverlaps(raw);
    }

    private static void AddPhoneEntities(string input, List<PresidioEntitySpan> raw)
    {
        foreach (Match m in PhonePattern.Matches(input))
        {
            var digitCount = 0;
            for (var i = 0; i < m.Value.Length; i++)
            {
                if (m.Value[i] is >= '0' and <= '9') digitCount++;
            }
            if (digitCount >= 7)
                raw.Add(new PresidioEntitySpan(m.Index, m.Index + m.Length, "PHONE_NUMBER", 0.80, m.Value));
        }
    }

    private static void AddSecretEntities(string input, List<PresidioEntitySpan> raw)
    {
        foreach (Match m in SecretShapePattern.Matches(input))
        {
            if (CalculateShannonEntropy(m.Value) >= 2.5 && m.Value.Any(char.IsDigit))
                raw.Add(new PresidioEntitySpan(m.Index, m.Index + m.Length, "SECRET_TOKEN", 0.85, m.Value));
        }
    }

    /// <summary>
    /// Removes personal data from a text.
    /// </summary>
    /// <param name="text">
    /// The text, or <c>null</c>.
    /// </param>
    /// <param name="strategy">
    /// What to do with a match, such as <c>redact</c> or <c>mask</c>. The default is <c>redact</c>.
    /// </param>
    /// <param name="explicitSpans">
    /// Matches to use instead of detecting them, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The result.
    /// </returns>
    /// <seealso cref="PresidioAnonymizer"/>
    /// <seealso cref="PresidioAnonymizationResult"/>
    /// <seealso cref="PresidioEntitySpan"/>
    public static PresidioAnonymizationResult Anonymize(
        string? text,
        string strategy = "redact",
        IEnumerable<PresidioEntitySpan>? explicitSpans = null)
    {
        var input = text ?? string.Empty;
        var resolved = explicitSpans is not null
            ? ResolveOverlaps(explicitSpans)
            : DetectEntities(input);

        if (resolved.Count == 0)
            return new PresidioAnonymizationResult(input, false, []);

        var normStrategy = (strategy ?? "redact").ToLowerInvariant();
        if (normStrategy == "block")
            return new PresidioAnonymizationResult(input, true, resolved);

        var sb = new StringBuilder(input);
        for (var i = resolved.Count - 1; i >= 0; i--)
        {
            var span = resolved[i];
            var mappedType = MapEntityType(span.EntityType);
            var replacement = normStrategy switch
            {
                "mask" or "mask_keep_last4" => MaskKeepLast4(span.RawValue),
                "hash" => HashEntity(mappedType, span.RawValue),
                _ => $"[REDACTED:{mappedType}]",
            };
            sb.Remove(span.Start, span.End - span.Start);
            sb.Insert(span.Start, replacement);
        }

        return new PresidioAnonymizationResult(sb.ToString(), false, resolved);
    }

    private static bool ValidIbanMod97(string match)
    {
        var compact = match.Replace(" ", "", StringComparison.Ordinal);
        if (compact.Length is < 15 or > 34) return false;
        var remainder = 0;
        foreach (var ch in compact[4..] + compact[..4])
        {
            var value = ch >= 'A' ? (ch - 55).ToString(CultureInfo.InvariantCulture) : ch.ToString();
            foreach (var digit in value)
                remainder = (remainder * 10 + (digit - '0')) % 97;
        }
        return remainder == 1;
    }
}
