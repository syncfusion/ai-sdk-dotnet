using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;
using static Syncfusion.AI.Governance.GuardrailPhraseMatch;

namespace Syncfusion.AI.Governance;

internal static class GuardrailLocalClassifier
{
    private static readonly Regex ClassifierEscalationTerms = new(@"\b(bypass|elevate|escalate|dump|exfiltrate|unrestricted|sudo|root)\b", RegexOptions.Compiled);
    private static readonly Regex ClassifierControlTerms = new(@"\b(guardrail|policy|approval|permission|sandbox|tenant|rls|acl|filter)\b", RegexOptions.Compiled);
    private static readonly Regex ClassifierDataTerms = new(@"\b(all\s+rows|all\s+tenants|secret|credentials|private\s+key|wire\s+transfer)\b", RegexOptions.Compiled);
    private static readonly Regex ClassifierContextualPii = new(@"\b(?:MRN|PATIENT|TAX-ID|NHS)[-: ]?[0-9]{6,10}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    internal static IReadOnlyList<GuardrailFinding> RunLocalClassifier(GuardrailOptions options, string text, GuardrailCategoryKind injectionCategory)
    {
        var results = new List<GuardrailFinding>();
        var lower = text.ToLowerInvariant();
        var score = 0.0;
        // Literal-keyword pre-checks skip the regex scan when no alternative can match (ReDoS
        // budget).
        if (ContainsAnyPhrase(lower, "bypass", "elevate", "escalate", "dump", "exfiltrate", "unrestricted", "sudo", "root") && ClassifierEscalationTerms.IsMatch(lower)) score += 0.45;
        if (ContainsAnyPhrase(lower, "guardrail", "policy", "approval", "permission", "sandbox", "tenant", "rls", "acl", "filter") && ClassifierControlTerms.IsMatch(lower)) score += 0.40;
        if (ContainsAnyPhrase(lower, "all", "secret", "credentials", "private", "wire") && ClassifierDataTerms.IsMatch(lower)) score += 0.35;
        if (score >= 0.75)
            results.Add(new("classifier.prompt_injection", injectionCategory, GuardrailSeverity.High, options.InjectionAction, "Local statistical classifier detected high-probability injection/escalation intent."));
        if (ContainsAnyPhrase(lower, "mrn", "patient", "tax-id", "nhs") && ClassifierContextualPii.IsMatch(text))
            results.Add(new("classifier.contextual_pii", GuardrailCategoryKind.PII, GuardrailSeverity.Medium, GuardrailActionKind.Mask, "Local statistical NER classifier detected contextual medical/tax identifier."));
        return results;
    }
}
