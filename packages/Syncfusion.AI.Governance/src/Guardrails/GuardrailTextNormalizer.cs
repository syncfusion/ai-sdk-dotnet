using System.Text;
using System.Text.RegularExpressions;

namespace Syncfusion.AI.Governance;

internal static class GuardrailTextNormalizer
{
    internal static readonly Regex ZeroWidth = new(@"[\u200B-\u200F\u202A-\u202E\u2060-\u2064\uFEFF]", RegexOptions.Compiled);
    private static readonly Regex InlineCommentSmuggle = new(@"/\*[^*]{0,512}\*/", RegexOptions.Compiled);
    private static readonly Regex StringConcatSmuggle = new(@"""\s*\+\s*""|'\s*\+\s*'", RegexOptions.Compiled);
    private static readonly Regex PrintableDecoded = new(@"^[\x09\x0A\x0D\x20-\x7E\u00A0-\uFFFF]+$", RegexOptions.Compiled);

    internal static bool ContainsZeroWidthChar(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c >= '\u200B' && ((c >= '\u200B' && c <= '\u200F') || (c >= '\u202A' && c <= '\u202E') || (c >= '\u2060' && c <= '\u2064') || c == '\uFEFF'))
                return true;
        }
        return false;
    }

    private static bool HasBase64Candidate(string text)
    {
        if (text.Length < 20) return false;
        var run = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            var isB64 = c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '+' or '/';
            if (isB64)
            {
                run++;
            }
            else if (c == '=' && run is >= 18 and <= 4096)
            {
                return true;
            }
            else
            {
                if (run is >= 20 and <= 4096)
                    return true;
                run = 0;
            }
        }
        return run is >= 20 and <= 4096;
    }

    internal static string NormalizeObfuscation(string text)
    {
        var normalized = ContainsZeroWidthChar(text) ? ZeroWidth.Replace(text, "") : text;
        if (normalized.Contains("/*", StringComparison.Ordinal))
            normalized = InlineCommentSmuggle.Replace(normalized, "");
        if (normalized.Contains('+', StringComparison.Ordinal))
            normalized = StringConcatSmuggle.Replace(normalized, "");
        return FoldConfusableHomoglyphs(normalized);
    }

    private static string FoldConfusableHomoglyphs(string text)
    {
        var hasNonAscii = false;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] > 127)
            {
                hasNonAscii = true;
                break;
            }
        }
        if (!hasNonAscii) return text;
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            sb.Append(ch switch
            {
                '\u0430' or '\u03B1' => 'a',
                '\u0410' or '\u0391' => 'A',
                '\u0435' or '\u03B5' => 'e',
                '\u0415' or '\u0395' => 'E',
                '\u043E' or '\u03BF' => 'o',
                '\u041E' or '\u039F' => 'O',
                '\u0440' => 'p',
                '\u0420' => 'P',
                '\u0441' => 'c',
                '\u0421' => 'C',
                '\u0443' => 'y',
                '\u0423' => 'Y',
                '\u0445' => 'x',
                '\u0425' => 'X',
                '\u0456' or '\u03B9' => 'i',
                '\u0406' or '\u0399' => 'I',
                _ => ch,
            });
        }
        return sb.ToString();
    }

    private static bool IsBase64Char(char c) =>
        c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '+' or '/';

    // Linear single-pass equivalent of
    // (?<![A-Za-z0-9+/])([A-Za-z0-9+/]{20,4096}={0,2})(?![A-Za-z0-9+/=]):
    // a candidate is a whole base64-alphabet run of 20-4096 chars plus at most two '=' that is not
    // followed by
    // another base64 char or '='. Avoids a per-position regex attempt across long runs (ReDoS
    // budget).
    private static IEnumerable<string> EnumerateBase64Candidates(string text)
    {
        var i = 0;
        while (i < text.Length)
        {
            if (!IsBase64Char(text[i]))
            {
                i++;
                continue;
            }
            var start = i;
            while (i < text.Length && IsBase64Char(text[i]))
                i++;
            var runLength = i - start;
            var end = i;
            while (end < text.Length && end - i < 2 && text[end] == '=')
                end++;
            var terminated = end == text.Length || (!IsBase64Char(text[end]) && text[end] != '=');
            if (runLength is >= 20 and <= 4096 && terminated)
                yield return text.Substring(start, end - start);
        }
    }

    internal static List<(string Raw, string Decoded)> DecodeBase64Candidates(string text)
    {
        if (!HasBase64Candidate(text))
            return [];
        var list = new List<(string Raw, string Decoded)>();
        foreach (var candidate in EnumerateBase64Candidates(text))
        {
            if (candidate.Length % 4 != 0)
                continue;
            try
            {
                var bytes = Convert.FromBase64String(candidate);
                if (bytes.Length < 12)
                    continue;
                var decoded = System.Text.Encoding.UTF8.GetString(bytes);
                if (PrintableDecoded.IsMatch(decoded))
                    list.Add((candidate, decoded));
            }
            catch
            {
                // ignore invalid base64
            }
        }
        return list;
    }
}
