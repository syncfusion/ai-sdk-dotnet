using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Two-phase tool authorization and declarative Rego-subset policy evaluation.
/// Supported Rego subset grammar:
/// DefaultRule  := "default" "decision" (":=" | "=") ('"approved"' | '"denied"' |
/// '"requires_user_approval"')
/// DecisionRule := "decision" (":=" | "=") ('"approved"' | '"denied"' | '"requires_user_approval"')
/// "{" Condition ((";" | LF) Condition)* "}"
///   Condition    := ["not"] 'input.identity.roles["' RoleName '"]'
///                 | Path ("==" | "!=" | "&gt;=" | "&lt;=" | "&gt;" | "&lt;") (Literal | Path)
///   Path         := "input.toolName" | "input.identity.tenantId" | "input.identity.userId"
/// | "input.identity.claims.&lt;key&gt;" | "input.arguments.&lt;key&gt;" |
/// "input.input.&lt;key&gt;"
/// Any statement or condition line outside this grammar throws <c>FormatException</c>.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Governance;
///
/// var authorization = new SfToolAuthorization([
///     new ToolAuthorizationPolicy(
///         "refund_order", RequiredRoles: new HashSet&lt;string&gt; { "finance" }),
/// ]);
/// var call = new ToolCall("call-1", "refund_order", """{"orderId":42}""");
///
/// var claims = new Dictionary&lt;string, string&gt;();
/// var financeRoles = new HashSet&lt;string&gt; { "finance" };
/// var supportRoles = new HashSet&lt;string&gt; { "support" };
/// var finance = new TenantIdentityContext("t1", "u1", financeRoles, claims);
/// var support = new TenantIdentityContext("t1", "u2", supportRoles, claims);
/// var approved = await authorization.EvaluatePolicyAsync(call, finance);
/// var denied = await authorization.EvaluatePolicyAsync(call, support);
/// Console.WriteLine($"{approved} {denied}"); // Approved Denied
/// </code>
/// </example>
/// <param name="policies">
/// The policy for each tool, by tool name, or <c>null</c> for none.
/// </param>
/// <param name="opaEngine">
/// An OPA engine that decides first when set, or <c>null</c>.
/// </param>
/// <seealso cref="ToolAuthorizationPolicy"/>
/// <seealso cref="IOpaPolicyEngine"/>
public sealed class SfToolAuthorization(IEnumerable<ToolAuthorizationPolicy>? policies = null, IOpaPolicyEngine? opaEngine = null) : IToolAuthorizationEnforcer
{
    private static readonly Regex RegoDefaultStatement = new(@"^default\s+decision\s*:?=\s*""(approved|denied|requires_user_approval)""\s*;?$", RegexOptions.IgnoreCase);
    private static readonly Regex RegoBlockHeader = new(@"^decision\s*:?=\s*""(approved|denied|requires_user_approval)""\s*$", RegexOptions.IgnoreCase);

    private readonly Dictionary<string, ToolAuthorizationPolicy> _policies =
        (policies ?? []).ToDictionary(policy => policy.ToolName, StringComparer.Ordinal);

    /// <inheritdoc/>
    public Task<IReadOnlyList<ToolDeclaration>> FilterVisibleToolsAsync(IReadOnlyList<ToolDeclaration> declaredTools, TenantIdentityContext identity, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ToolDeclaration>>(
            declaredTools.Where(tool => !_policies.TryGetValue(tool.Name, out var policy) || SatisfiesStatic(policy, identity)).ToList());

    /// <inheritdoc/>
    public async Task<ToolAuthorizationDecisionKind> EvaluatePolicyAsync(ToolCall call, TenantIdentityContext identity, CancellationToken ct = default)
    {
        using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(call.InputJson) ? "{}" : call.InputJson);
        if (opaEngine is not null)
        {
            var opaDecision = await opaEngine.EvaluateAsync(call.Name, document.RootElement, identity, ct).ConfigureAwait(false);
            if (opaDecision is ToolAuthorizationDecisionKind.Denied or ToolAuthorizationDecisionKind.RequiresUserApproval)
                return opaDecision;
        }
        if (!_policies.TryGetValue(call.Name, out var policy)) return ToolAuthorizationDecisionKind.Approved;
        if (!SatisfiesStatic(policy, identity)) return ToolAuthorizationDecisionKind.Denied;
        if (policy.ArgumentValidator is not null && !await policy.ArgumentValidator(identity, document.RootElement, ct).ConfigureAwait(false))
            return ToolAuthorizationDecisionKind.Denied;
        var policyText = policy.EffectiveRegoSubsetPolicyText;
        if (!string.IsNullOrWhiteSpace(policyText))
        {
            var regoDecision = EvaluateRegoSubsetPolicy(policyText, call.Name, document.RootElement, identity);
            if (regoDecision is ToolAuthorizationDecisionKind.Denied or ToolAuthorizationDecisionKind.RequiresUserApproval)
                return regoDecision;
        }
        if (policy.PolicyEvaluator is not null)
        {
            var decision = await policy.PolicyEvaluator(identity, document.RootElement, ct).ConfigureAwait(false);
            return decision is ToolAuthorizationDecisionKind.Denied or ToolAuthorizationDecisionKind.RequiresUserApproval ? decision : ToolAuthorizationDecisionKind.Approved;
        }
        return ToolAuthorizationDecisionKind.Approved;
    }

    private static ToolAuthorizationDecisionKind ParseRegoDecision(string text) => text.ToLowerInvariant() switch
    {
        "approved" => ToolAuthorizationDecisionKind.Approved,
        "denied" => ToolAuthorizationDecisionKind.Denied,
        _ => ToolAuthorizationDecisionKind.RequiresUserApproval,
    };

    /// <summary>
    /// Evaluates a policy written in the supported part of Rego.
    /// </summary>
    /// <param name="regoSubsetPolicyText">
    /// The policy.
    /// </param>
    /// <param name="toolName">
    /// The tool.
    /// </param>
    /// <param name="arguments">
    /// The call's arguments.
    /// </param>
    /// <param name="identity">
    /// The user.
    /// </param>
    /// <returns>
    /// The decision. It is <c>ToolAuthorizationDecisionKind.Approved</c> when no rule applies.
    /// </returns>
    /// <seealso cref="SfToolAuthorization"/>
    public static ToolAuthorizationDecisionKind EvaluateRegoSubsetPolicy(string regoSubsetPolicyText, string toolName, JsonElement arguments, TenantIdentityContext identity)
    {
        var stripped = StripRegoComments(regoSubsetPolicyText ?? "");
        var currentDecision = ToolAuthorizationDecisionKind.Approved;
        var idx = 0;
        while (idx < stripped.Length)
        {
            while (idx < stripped.Length && (char.IsWhiteSpace(stripped[idx]) || stripped[idx] == ';'))
                idx++;
            if (idx >= stripped.Length)
                break;

            var braceOpen = stripped.IndexOf('{', idx);
            var lineEnd = stripped.IndexOfAny(['\r', '\n'], idx);
            if (braceOpen < 0 || (lineEnd >= 0 && lineEnd < braceOpen))
            {
                var end = lineEnd >= 0 ? lineEnd : stripped.Length;
                var stmt = stripped[idx..end].Trim();
                idx = end;
                if (stmt.Length == 0) continue;
                currentDecision = ParseRegoDefaultStatement(stmt);
                continue;
            }

            var header = stripped[idx..braceOpen].Trim();
            var headerMatch = RegoBlockHeader.Match(header);
            if (!headerMatch.Success)
                throw new FormatException($"Unsupported or unparseable Rego subset block header: '{header}'.");

            var targetText = headerMatch.Groups[1].Value.ToLowerInvariant();
            var targetDecision = ParseRegoDecision(targetText);
            var braceClose = FindMatchingCloseBrace(stripped, braceOpen);
            if (braceClose < 0)
                throw new FormatException($"Unclosed '{{' in Rego subset policy near '{header}'.");

            var body = stripped[(braceOpen + 1)..braceClose];
            var lines = SplitRegoBlockBody(body, targetText);

            if (AreAllRegoConditionsTrue(lines, toolName, arguments, identity))
                currentDecision = targetDecision;

            idx = braceClose + 1;
        }
        return currentDecision;
    }

    private static bool AreAllRegoConditionsTrue(List<string> lines, string toolName, JsonElement arguments, TenantIdentityContext identity)
    {
        var allTrue = true;
        foreach (var line in lines)
        {
            var condResult = EvaluateRegoCondition(line, toolName, arguments, identity);
            if (!condResult)
                allTrue = false;
        }
        return allTrue;
    }

    private static ToolAuthorizationDecisionKind ParseRegoDefaultStatement(string stmt)
    {
        var defaultMatch = RegoDefaultStatement.Match(stmt);
        if (!defaultMatch.Success)
            throw new FormatException($"Unsupported or unparseable Rego subset statement: '{stmt}'.");
        return ParseRegoDecision(defaultMatch.Groups[1].Value);
    }

    private static List<string> SplitRegoBlockBody(string body, string targetText)
    {
        var lines = body
            .Split(['\r', '\n', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => line.Length > 0)
            .ToList();
        if (lines.Count == 0)
            throw new FormatException($"Empty condition block in Rego subset policy for 'decision = \"{targetText}\"'.");
        return lines;
    }

    /// <inheritdoc/>
    public async Task<bool> AuthorizeExecutionAsync(ToolCall call, TenantIdentityContext identity, CancellationToken ct = default) =>
        await EvaluatePolicyAsync(call, identity, ct).ConfigureAwait(false) != ToolAuthorizationDecisionKind.Denied;

    /// <inheritdoc/>
    public Task<bool> AuthorizeApprovalAsync(string toolName, TenantIdentityContext initiator, TenantIdentityContext approver, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(initiator.TenantId) || string.IsNullOrWhiteSpace(approver.TenantId)) return Task.FromResult(false);
        if (!string.Equals(initiator.TenantId, approver.TenantId, StringComparison.Ordinal)) return Task.FromResult(false);
        if (!_policies.TryGetValue(toolName, out var policy)) return Task.FromResult(true);
        if (!policy.IsSelfApprovalAllowed && string.Equals(initiator.UserId, approver.UserId, StringComparison.Ordinal)) return Task.FromResult(false);
        if (!string.IsNullOrWhiteSpace(policy.ApprovalRole) && !approver.Roles.Contains(policy.ApprovalRole)) return Task.FromResult(false);
        return Task.FromResult(true);
    }

    /// <summary>
    /// Checks whether a tool may be offered through MCP.
    /// </summary>
    /// <param name="toolName">
    /// The tool.
    /// </param>
    /// <returns>
    /// <c>true</c> if the tool's policy allows it.
    /// </returns>
    /// <seealso cref="SfToolAuthorization"/>
    public bool IsExposedViaMcp(string toolName) => _policies.TryGetValue(toolName, out var policy) && policy.ShouldExposeViaMcp;

    /// <summary>
    /// Checks whether a tool's policy opts it out of the approval an MCP call needs by default.
    /// </summary>
    /// <param name="toolName">
    /// The tool.
    /// </param>
    /// <returns>
    /// <c>true</c> if the policy sets <c>IsMcpApprovalSkipped</c>.
    /// </returns>
    /// <seealso cref="SfToolAuthorization"/>
    public bool IsMcpApprovalSkipped(string toolName) => _policies.TryGetValue(toolName, out var policy) && policy.IsMcpApprovalSkipped;

    private static bool SatisfiesStatic(ToolAuthorizationPolicy policy, TenantIdentityContext identity)
    {
        if (policy.RequiredRoles is { Count: > 0 } && !policy.RequiredRoles.Any(identity.Roles.Contains)) return false;
        foreach (var (claim, value) in policy.RequiredClaims ?? new Dictionary<string, string>())
        {
            if (!identity.Claims.TryGetValue(claim, out var actual) || actual != value) return false;
        }
        return true;
    }

    private static string StripRegoComments(string text)
    {
        var sb = new StringBuilder(text.Length);
        var inQuote = '\0';
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (inQuote != '\0')
            {
                sb.Append(ch);
                if (ch == inQuote && (i == 0 || text[i - 1] != '\\'))
                    inQuote = '\0';
            }
            else if (ch is '"' or '\'')
            {
                inQuote = ch;
                sb.Append(ch);
            }
            else if (ch == '#')
            {
                while (i < text.Length && text[i] != '\n' && text[i] != '\r')
                    i++;
                if (i < text.Length)
                    sb.Append(text[i]);
            }
            else
            {
                sb.Append(ch);
            }
        }
        return sb.ToString();
    }

    private static int FindMatchingCloseBrace(string text, int openIndex)
    {
        var inQuote = '\0';
        for (var i = openIndex + 1; i < text.Length; i++)
        {
            var ch = text[i];
            if (inQuote != '\0')
            {
                if (ch == inQuote && text[i - 1] != '\\')
                    inQuote = '\0';
            }
            else if (ch is '"' or '\'')
            {
                inQuote = ch;
            }
            else if (ch == '{')
            {
                throw new FormatException("Nested '{' is not supported in the Rego subset grammar.");
            }
            else if (ch == '}')
            {
                return i;
            }
        }
        return -1;
    }

    private static bool IsValidRegoPath(string path) =>
        path is "input.toolName" or "input.identity.tenantId" or "input.identity.userId"
        || (path.StartsWith("input.identity.claims.", StringComparison.Ordinal) && path.Length > "input.identity.claims.".Length)
        || (path.StartsWith("input.arguments.", StringComparison.Ordinal) && path.Length > "input.arguments.".Length)
        || (path.StartsWith("input.input.", StringComparison.Ordinal) && path.Length > "input.input.".Length);

    private static bool EvaluateRegoCondition(string expr, string toolName, JsonElement arguments, TenantIdentityContext identity)
    {
        var roleMatch = Regex.Match(expr, @"^(not\s+)?input\.identity\.roles\[\s*""([^""]+)""\s*\]$");
        if (roleMatch.Success)
        {
            var hasRole = identity.Roles.Contains(roleMatch.Groups[2].Value);
            return roleMatch.Groups[1].Success ? !hasRole : hasRole;
        }
        var cmp = Regex.Match(expr, @"^([A-Za-z0-9_.]+)\s*(==|!=|>=|<=|>|<)\s*(.+)$");
        if (!cmp.Success)
            throw new FormatException($"Unparseable Rego subset condition line: '{expr}'.");
        var leftPath = cmp.Groups[1].Value;
        if (!IsValidRegoPath(leftPath))
            throw new FormatException($"Unsupported Rego subset path '{leftPath}' in condition: '{expr}'.");
        var left = ResolveRegoPath(leftPath, toolName, arguments, identity);
        var op = cmp.Groups[2].Value;
        var rawRight = cmp.Groups[3].Value.Trim();
        var right = ResolveRegoRightOperand(rawRight, expr, toolName, arguments, identity);
        return CompareRegoValues(left, op, right);
    }

    private static string? ResolveRegoRightOperand(string rawRight, string expr, string toolName, JsonElement arguments, TenantIdentityContext identity)
    {
        string? right;
        if ((rawRight.StartsWith('"') && rawRight.EndsWith('"') && rawRight.Length >= 2)
            || (rawRight.StartsWith('\'') && rawRight.EndsWith('\'') && rawRight.Length >= 2))
        {
            right = rawRight[1..^1];
        }
        else if (rawRight.StartsWith("input.", StringComparison.Ordinal))
        {
            if (!IsValidRegoPath(rawRight))
                throw new FormatException($"Unsupported Rego subset path '{rawRight}' in condition: '{expr}'.");
            right = ResolveRegoPath(rawRight, toolName, arguments, identity);
        }
        else if (rawRight is "true" or "false" || double.TryParse(rawRight, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
        {
            right = rawRight;
        }
        else
        {
            throw new FormatException($"Unsupported Rego subset right-hand operand '{rawRight}' in condition: '{expr}'.");
        }
        return right;
    }

    private static bool CompareRegoValues(string? left, string op, string? right)
    {
        if (double.TryParse(left, NumberStyles.Float, CultureInfo.InvariantCulture, out var lNum)
            && double.TryParse(right, NumberStyles.Float, CultureInfo.InvariantCulture, out var rNum))
        {
            return op switch
            {
                "==" => Math.Abs(lNum - rNum) < 1e-9,
                "!=" => Math.Abs(lNum - rNum) >= 1e-9,
                ">" => lNum > rNum,
                ">=" => lNum >= rNum,
                "<" => lNum < rNum,
                "<=" => lNum <= rNum,
                _ => false,
            };
        }
        return op switch
        {
            "==" => string.Equals(left, right, StringComparison.Ordinal),
            "!=" => !string.Equals(left, right, StringComparison.Ordinal),
            _ => false,
        };
    }

    private static string? ResolveRegoPath(string path, string toolName, JsonElement arguments, TenantIdentityContext identity)
    {
        if (path == "input.toolName") return toolName;
        if (path == "input.identity.tenantId") return identity.TenantId;
        if (path == "input.identity.userId") return identity.UserId;
        if (path.StartsWith("input.identity.claims.", StringComparison.Ordinal))
            return identity.Claims.GetValueOrDefault(path["input.identity.claims.".Length..]);
        var argPrefix = path.StartsWith("input.arguments.", StringComparison.Ordinal)
            ? "input.arguments."
            : path.StartsWith("input.input.", StringComparison.Ordinal)
                ? "input.input."
                : null;
        if (argPrefix is not null && arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(path[argPrefix.Length..], out var prop))
            return prop.ValueKind == JsonValueKind.String ? prop.GetString() : prop.GetRawText();
        return null;
    }
}
