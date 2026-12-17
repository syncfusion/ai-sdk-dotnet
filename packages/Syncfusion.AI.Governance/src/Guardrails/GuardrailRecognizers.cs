using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;
using static Syncfusion.AI.Governance.GuardrailPhraseMatch;

namespace Syncfusion.AI.Governance;

internal static class GuardrailRecognizers
{
    internal sealed record Recognizer(string RuleId, GuardrailCategoryKind Category, GuardrailSeverity Severity, string Token, Regex[] Patterns, Func<string, bool>? Valid = null, bool Reversible = true, Func<string, bool>? FastCandidateCheck = null);

    private static bool ContainsBoundedDigitCandidate(string text, int minDigits, int maxDigits)
    {
        var i = 0;
        while (i < text.Length)
        {
            if (text[i] is not (>= '0' and <= '9'))
            {
                i++;
                continue;
            }
            var digits = ScanDigitRun(text, ref i);
            if (digits >= minDigits && digits <= maxDigits)
                return true;
        }
        return false;
    }

    private static int ScanDigitRun(string text, ref int i)
    {
        var digits = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c is >= '0' and <= '9')
            {
                digits++;
                i++;
            }
            else if ((c == ' ' || c == '-' || c == '.') && i + 1 < text.Length && text[i + 1] is >= '0' and <= '9')
            {
                i++;
            }
            else if (c == ')' && i + 2 < text.Length && text[i + 1] == ' ' && text[i + 2] is >= '0' and <= '9')
            {
                i += 2;
            }
            else if (c == ')' && i + 1 < text.Length && text[i + 1] is >= '0' and <= '9')
            {
                i++;
            }
            else
            {
                break;
            }
        }
        return digits;
    }

    private static bool ContainsIbanPrefix(string text)
    {
        for (var i = 0; i + 4 < text.Length; i++)
        {
            if (text[i] is >= 'A' and <= 'Z'
                && text[i + 1] is >= 'A' and <= 'Z'
                && text[i + 2] is >= '0' and <= '9'
                && text[i + 3] is >= '0' and <= '9')
            {
                return true;
            }
        }
        return false;
    }

    private static bool Luhn(string digits)
    {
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

    private static bool ValidSsn(string match) => PiiDetectors.IsValidSsn(match);

    private static bool ValidCard(string match) => PiiDetectors.IsValidCard(match);

    private static bool ValidIban(string match) => PiiDetectors.IsValidIban(match);

    private static readonly Recognizer[] Recognizers =
    [
        new("secret.credential", GuardrailCategoryKind.Secret, GuardrailSeverity.High, "SECRET",
            PiiDetectors.GetPatterns(PiiKind.ApiKey),
            Reversible: false,
            FastCandidateCheck: static t => ContainsAnyPhrase(t, "sk-", "sk_", "pk_", "pk-", "rk_", "rk-", "akia", "ghp_", "gho_", "ghu_", "ghs_", "ghr_", "xox", "aiza", "npm_", "private key", "bearer ", "password", "passwd", "pwd", "secret", "api_key", "api-key", "apikey", "access_token", "access-token", "accesstoken")),
        new("pii.us_ssn", GuardrailCategoryKind.PII, GuardrailSeverity.High, "SSN", PiiDetectors.GetPatterns(PiiKind.Ssn), ValidSsn, FastCandidateCheck: static t => t.Contains('-', StringComparison.Ordinal)),
        new("pii.credit_card", GuardrailCategoryKind.PII, GuardrailSeverity.High, "CARD", PiiDetectors.GetPatterns(PiiKind.Card), ValidCard, FastCandidateCheck: static t => ContainsBoundedDigitCandidate(t, 13, 19)),
        new("pii.iban", GuardrailCategoryKind.PII, GuardrailSeverity.Medium, "IBAN", PiiDetectors.GetPatterns(PiiKind.Iban), ValidIban, FastCandidateCheck: ContainsIbanPrefix),
        new("pii.email", GuardrailCategoryKind.PII, GuardrailSeverity.Medium, "EMAIL", PiiDetectors.GetPatterns(PiiKind.Email), FastCandidateCheck: static t => t.Contains('@', StringComparison.Ordinal) && t.Contains('.', StringComparison.Ordinal)),
        new("pii.phone", GuardrailCategoryKind.PII, GuardrailSeverity.Medium, "PHONE", PiiDetectors.GetPatterns(PiiKind.Phone), FastCandidateCheck: static t => ContainsBoundedDigitCandidate(t, 10, 12)),
        new("pii.mac_address", GuardrailCategoryKind.PII, GuardrailSeverity.Low, "MAC", PiiDetectors.GetPatterns(PiiKind.Mac), FastCandidateCheck: static t => t.Contains(':', StringComparison.Ordinal) || t.Contains('-', StringComparison.Ordinal)),
    ];

    internal static IEnumerable<Recognizer> AllRecognizers(IEnumerable<GuardrailCustomPiiDescriptor> customPatterns)
    {
        foreach (var builtin in Recognizers)
            yield return builtin;
        foreach (var custom in customPatterns)
        {
            var ruleId = custom.Name.StartsWith("custom.", StringComparison.Ordinal) ? custom.Name : $"custom.{custom.Name}";
            yield return new Recognizer(ruleId, GuardrailCategoryKind.PII, GuardrailSeverity.Medium, custom.Token, [new Regex(custom.Pattern)], null, custom.IsReversible);
        }
    }
}
