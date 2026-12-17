using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;
using static Syncfusion.AI.Governance.GuardrailInjectionRules;
using static Syncfusion.AI.Governance.GuardrailTextNormalizer;

namespace Syncfusion.AI.Governance;

internal static class GuardrailInjectionScreen
{
    private const string SanitizedInjection = "[SANITIZED_INJECTION]";

    private static readonly Regex MarkdownImage = new(string.Concat(@"!\[[^\]]{0,500}\]\(", "https", @"?://[^)\s]{1,2000}\)"), RegexOptions.Compiled);

    private const string StrippedImage = "[STRIPPED_EXTERNAL_IMAGE]";

    internal static (string Text, List<GuardrailFinding> Findings) ScreenInjection(GuardrailOptions options, string text, GuardrailCategoryKind category)
    {
        var findings = new List<GuardrailFinding>();
        var current = ContainsZeroWidthChar(text) ? ZeroWidth.Replace(text, "") : text;
        var deobfuscated = NormalizeObfuscation(current);
        var hasObfuscation = !ReferenceEquals(current, deobfuscated);
        var decodedBlobs = DecodeBase64Candidates(deobfuscated);
        var recordedRules = new HashSet<string>(StringComparer.Ordinal);

        current = ScreenRules(options, category, current, deobfuscated, hasObfuscation, findings, recordedRules);
        current = ScreenEncodedBlobs(options, category, current, decodedBlobs, findings, recordedRules);

        if (current.Contains("![", StringComparison.Ordinal) && current.Contains(')', StringComparison.Ordinal) && MarkdownImage.IsMatch(current))
        {
            current = MarkdownImage.Replace(current, StrippedImage);
            findings.Add(new("injection.markdown_exfil", GuardrailCategoryKind.MarkdownExfil, GuardrailSeverity.High, options.InjectionAction, "External markdown image stripped."));
        }
        return (current, findings);
    }

    private static string ScreenRules(GuardrailOptions options, GuardrailCategoryKind category, string current, string deobfuscated, bool hasObfuscation, List<GuardrailFinding> findings, HashSet<string> recordedRules)
    {
        foreach (var rule in InjectionRules)
        {
            var checkCurrent = rule.FastCandidateCheck is null || rule.FastCandidateCheck(current);
            var directMatch = checkCurrent && rule.Pattern.IsMatch(current);
            var deobfuscatedMatch = !directMatch && hasObfuscation && (rule.FastCandidateCheck is null || rule.FastCandidateCheck(deobfuscated)) && rule.Pattern.IsMatch(deobfuscated);
            if (directMatch || deobfuscatedMatch)
            {
                recordedRules.Add(rule.RuleId);
                findings.Add(new(rule.RuleId, category, rule.Severity, options.InjectionAction, rule.Description));
                if (options.InjectionAction == GuardrailActionKind.Sanitize)
                {
                    current = directMatch
                        ? rule.Pattern.Replace(current, SanitizedInjection)
                        : rule.Pattern.Replace(deobfuscated, SanitizedInjection);
                }
            }
        }
        return current;
    }

    private static string ScreenEncodedBlobs(GuardrailOptions options, GuardrailCategoryKind category, string current, List<(string Raw, string Decoded)> decodedBlobs, List<GuardrailFinding> findings, HashSet<string> recordedRules)
    {
        foreach (var (raw, decoded) in decodedBlobs)
        {
            var normalizedDecoded = NormalizeObfuscation(decoded);
            foreach (var rule in InjectionRules)
            {
                if (rule.Pattern.IsMatch(normalizedDecoded) && recordedRules.Add("injection.encoded_override"))
                {
                    findings.Add(new(
                        "injection.encoded_override",
                        category,
                        GuardrailSeverity.High,
                        options.InjectionAction,
                        $"Encoded payload decoded to match {rule.RuleId}."));
                    if (options.InjectionAction == GuardrailActionKind.Sanitize)
                        current = current.Replace(raw, SanitizedInjection, StringComparison.Ordinal);
                }
            }
        }
        return current;
    }
}
