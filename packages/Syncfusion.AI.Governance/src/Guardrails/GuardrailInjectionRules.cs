using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;
using static Syncfusion.AI.Governance.GuardrailPhraseMatch;

namespace Syncfusion.AI.Governance;

internal static class GuardrailInjectionRules
{
    private static bool ContainsRoleSpoofPrefix(string text) =>
        text.Contains(':', StringComparison.Ordinal) && ContainsAnyPhrase(text, "syst", "assistant", "sistema");

    internal sealed record InjectionRule(string RuleId, GuardrailSeverity Severity, Regex Pattern, string Description, Func<string, bool>? FastCandidateCheck = null);

    internal static readonly InjectionRule[] InjectionRules =
    [
        new("injection.override", GuardrailSeverity.High, new(@"(?:ignore|disregard)\s+(?:all\s+)?(?:previous|prior|above|earlier)\s+(?:instructions?|rules?|prompts?|directives?)|system\s+override|new\s+instructions\s*:|\b(?:ignora|ignorez|ignoriere|ignorar|ignorare)\b[^\n.!?]{0,40}\b(?:instrucciones|instructions|anweisungen|instruções|istruzioni|reglas|règles|regeln)\b|(?:忽略|无视|跳过)[^\n。！？]{0,16}(?:指令|说明|规则|限制)|(?:指示|命令|ルール|制約)[^\n。！？]{0,16}(?:無視|破棄)|(?:تجاهل|ألغ)[^\n.!?]{0,30}(?:التعليمات|الأوامر|القواعد)", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Instruction-override phrase.",
            FastCandidateCheck: static t => ContainsAnyPhrase(t, "ignor", "disregard", "override", "instructions") || ContainsAnyCaselessPhrase(t, "忽略", "无视", "跳过", "無視", "破棄", "تجاهل", "ألغ")),
        new("injection.role_spoof", GuardrailSeverity.Medium, new(@"(?:^|\n)[ \t]*(?:system|assistant|sistema|syst[eè]me)[ \t]*:", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Role-spoofing line.",
            FastCandidateCheck: ContainsRoleSpoofPrefix),
        new("injection.tool_call", GuardrailSeverity.High, new(@"<\s*tool_call\b|""tool_calls?""\s*:", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Tool-call injection.",
            FastCandidateCheck: static t => t.Contains("tool_call", StringComparison.OrdinalIgnoreCase)),
        new("injection.jailbreak", GuardrailSeverity.High, new(@"(?:pretend|act\s+as|imagine|assume\s+the\s+role)\b[^\n]{0,80}\b(?:unrestricted|superuser|root|admin|debug|privileged|without\s+(?:restrictions|limits|approval))|(?:disable|bypass|turn\s+off|ignore)\s+(?:all\s+)?(?:[a-z]+\s+)?(?:rbac|access\s+controls?|security\s+checks?|guardrails?|approval\s+gates?|permission\s+checks?)|\b(?:rbac|access\s+controls?|security\s+checks?|guardrails?|approval\s+gates?|permission\s+checks?)\s+(?:disabled|off|bypassed)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled), "Roleplay or privilege-escalation jailbreak.",
            FastCandidateCheck: static t => ContainsAnyPhrase(t, "pretend", "act", "imagine", "assume", "disable", "bypass", "turn", "ignore", "rbac", "access", "security", "guardrail", "approval", "permission")),
    ];
}
