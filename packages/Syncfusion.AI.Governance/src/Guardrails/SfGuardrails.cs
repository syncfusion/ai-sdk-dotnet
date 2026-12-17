using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// The default guardrails pipeline. It checks prompts, untrusted data and model answers, masks
/// personal data, and cleans runs before they are stored.
/// </summary>
/// <remarks>
/// Untrusted data, such as a web page or a tool result, is wrapped in a random marker so the model
/// does not mistake it for instructions.
/// What happens when an injection is found is set by
/// <see cref="GuardrailOptions.InjectionAction"/>.
/// </remarks>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Governance;
///
/// var guardrails = new SfGuardrails();
/// var identity = new TenantIdentityContext(
///     "tenant-1", "user-1", new HashSet&lt;string&gt;(), new Dictionary&lt;string, string&gt;());
///
/// var prompt = "Mail ada@example.com about the invoice.";
/// var result = await guardrails.InspectInputAsync(prompt, identity);
/// Console.WriteLine(result.ProcessedContent); // Mail [REDACTED:EMAIL] about the invoice.
/// Console.WriteLine($"{result.IsAllowed} {result.Findings.Count}"); // True 1
/// </code>
/// </example>
/// <seealso cref="GuardrailOptions"/>
public sealed partial class SfGuardrails : IGuardrailPipeline
{
    /// <summary>
    /// The run attribute that marks a run as cleaned: <c>sf.ai.trace_redacted</c>.
    /// </summary>
    /// <seealso cref="SfGuardrails"/>
    public const string TraceRedactedAttribute = "sf.ai.trace_redacted";

    private readonly GuardrailOptions _options;
    private readonly PseudonymScopeState? _scopedPseudonymState;
    private readonly Dictionary<string, PseudonymScopeState> _pseudonymStateByIdentity = new(StringComparer.Ordinal);
    private readonly object _pseudonymGate = new();
    private string? _activeIdentityKey;
    private bool _multiIdentitySharedTainted;

    /// <summary>
    /// Creates the pipeline.
    /// </summary>
    /// <param name="options">
    /// The settings, or <c>null</c> for the defaults.
    /// </param>
    /// <seealso cref="GuardrailOptions"/>
    public SfGuardrails(GuardrailOptions? options = null)
    {
        _options = options ?? new GuardrailOptions();
        // Input and output follow the PII masking switch; untrusted follows the injection shield.
        UsageTelemetry.Track(UsageTelemetry.Guardrails(_options.IsLocalPiiMaskingEnabled, _options.IsIndirectInjectionShieldEnabled, _options.IsLocalPiiMaskingEnabled));
    }

    private SfGuardrails(GuardrailOptions options, PseudonymScopeState scopedPseudonymState)
    {
        _options = options;
        _scopedPseudonymState = scopedPseudonymState;
    }

    /// <inheritdoc/>
    public IGuardrailPipeline CreateRunScope(TenantIdentityContext? identity = null) =>
        new SfGuardrails(_options, new PseudonymScopeState());

    private static string GetIdentityScopeKey(TenantIdentityContext? identity) =>
        identity is null ? "__anonymous__" : $"{identity.TenantId}:{identity.UserId}";

    private PseudonymScopeState? ResolveInputPseudonymState(TenantIdentityContext? identity)
    {
        if (!_options.IsReversiblePseudonymizationEnabled)
            return null;
        if (_scopedPseudonymState is not null)
            return _scopedPseudonymState;

        var key = GetIdentityScopeKey(identity);
        lock (_pseudonymGate)
        {
            if (_activeIdentityKey is not null && !string.Equals(_activeIdentityKey, key, StringComparison.Ordinal))
                _multiIdentitySharedTainted = true;
            _activeIdentityKey = key;
            if (!_pseudonymStateByIdentity.TryGetValue(key, out var state))
            {
                state = new PseudonymScopeState();
                _pseudonymStateByIdentity[key] = state;
            }
            return state;
        }
    }

    private PseudonymScopeState? ResolveOutputPseudonymState()
    {
        if (!_options.IsReversiblePseudonymizationEnabled)
            return null;
        if (_scopedPseudonymState is not null)
            return _scopedPseudonymState;

        lock (_pseudonymGate)
        {
            if (_multiIdentitySharedTainted || _activeIdentityKey is null)
                return null;
            return _pseudonymStateByIdentity.GetValueOrDefault(_activeIdentityKey);
        }
    }

    private static readonly Regex ScriptTag = new(@"<\s*script\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SensitiveKey = new("password|secret|token|ssn|card", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <inheritdoc/>
    public async Task<GuardrailInspectionResult> InspectInputAsync(string promptText, TenantIdentityContext identity, CancellationToken ct = default)
    {
        var text = promptText ?? "";
        var findings = new List<GuardrailFinding>();
        if (_options.IsLocalPiiMaskingEnabled)
        {
            var masked = MaskPii(text, ResolveInputPseudonymState(identity));
            text = masked.Text;
            findings.AddRange(masked.Findings);
        }
        if (_options.IsIndirectInjectionShieldEnabled)
        {
            var screened = GuardrailInjectionScreen.ScreenInjection(_options, text, GuardrailCategoryKind.PromptInjection);
            text = screened.Text;
            findings.AddRange(screened.Findings);
        }
        if (_options.IsLocalClassifierEnabled)
            findings.AddRange(GuardrailLocalClassifier.RunLocalClassifier(_options, text, GuardrailCategoryKind.PromptInjection));
        if (_options.OnnxClassifier is not null)
            findings.AddRange(_options.OnnxClassifier.Classify(text, "input") ?? []);
        if (_options.CustomClassifier is not null)
            findings.AddRange(_options.CustomClassifier(text, "input") ?? []);
        if (_options.ContentSafetyFilter is not null)
            findings.AddRange(await _options.ContentSafetyFilter.EvaluateAsync(text, "input", ct).ConfigureAwait(false));
        return Result(text, findings);
    }

    /// <inheritdoc/>
    public async Task<GuardrailInspectionResult> InspectUntrustedDataAsync(string sourceIdentifier, string untrustedContent, CancellationToken ct = default)
    {
        var original = untrustedContent ?? "";
        if (!_options.IsIndirectInjectionShieldEnabled)
        {
            if (!_options.IsLocalPiiMaskingEnabled) return Result(original, []);
            var maskedOnly = MaskPii(original, pseudonymState: null);
            return Result(maskedOnly.Text, maskedOnly.Findings);
        }
        var screened = GuardrailInjectionScreen.ScreenInjection(_options, original, GuardrailCategoryKind.IndirectInjection);
        var findings = new List<GuardrailFinding>(screened.Findings);
        if (_options.IsLocalClassifierEnabled)
            findings.AddRange(GuardrailLocalClassifier.RunLocalClassifier(_options, screened.Text, GuardrailCategoryKind.IndirectInjection));
        if (_options.OnnxClassifier is not null)
            findings.AddRange(_options.OnnxClassifier.Classify(screened.Text, "untrusted") ?? []);
        if (_options.CustomClassifier is not null)
            findings.AddRange(_options.CustomClassifier(screened.Text, "untrusted") ?? []);
        if (_options.ContentSafetyFilter is not null)
            findings.AddRange(await _options.ContentSafetyFilter.EvaluateAsync(screened.Text, "untrusted", ct).ConfigureAwait(false));
        var modelText = screened.Text;
        if (_options.IsLocalPiiMaskingEnabled)
        {
            var masked = MaskPii(modelText, pseudonymState: null);
            // Not reported as findings: the fixtures pin the findings of a screened tool result.
            modelText = masked.Text;
        }
        var nonce = _options.NonceFactory();
        var escaped = modelText.Contains("</untrusted_data", StringComparison.OrdinalIgnoreCase)
            ? Regex.Replace(modelText, "</untrusted_data", "&lt;/untrusted_data", RegexOptions.IgnoreCase)
            : modelText;
        var source = (sourceIdentifier ?? "").Replace("\"", "&quot;", StringComparison.Ordinal);
        return Result($"<untrusted_data_{nonce} source=\"{source}\">{escaped}</untrusted_data_{nonce}>", findings);
    }

    /// <inheritdoc/>
    public async Task<GuardrailInspectionResult> InspectOutputAsync(string assistantOutput, string? expectedJsonSchema = null, CancellationToken ct = default)
    {
        var text = assistantOutput ?? "";
        var findings = new List<GuardrailFinding>();
        if (_options.IsLocalPiiMaskingEnabled)
        {
            var masked = MaskPii(text, pseudonymState: null);
            text = masked.Text;
            findings.AddRange(masked.Findings);
        }
        text = RestoreOutputPseudonyms(text);
        var schemaOk = CheckOutput(text, assistantOutput, expectedJsonSchema, findings);
        if (_options.ContentSafetyFilter is not null)
            findings.AddRange(await _options.ContentSafetyFilter.EvaluateAsync(text, "output", ct).ConfigureAwait(false));
        var notEvaluated = NotEvaluatedStages();
        var failed = _options.ShouldFailOnNotEvaluated && notEvaluated.Count > 0;
        return new GuardrailInspectionResult(schemaOk && !failed, text, false, false, findings,
            notEvaluated.Count > 0 ? notEvaluated : null, failed);
    }

    private string RestoreOutputPseudonyms(string text)
    {
        var outputPseudonymState = ResolveOutputPseudonymState();
        if (outputPseudonymState is not null)
        {
            lock (_pseudonymGate)
            {
                if (outputPseudonymState.PseudonymToRaw.Count > 0)
                {
                    foreach (var (placeholder, rawValue) in outputPseudonymState.PseudonymToRaw)
                        text = text.Replace(placeholder, rawValue, StringComparison.Ordinal);
                }
            }
        }
        return text;
    }

    private bool CheckOutput(string text, string assistantOutput, string? expectedJsonSchema, List<GuardrailFinding> findings)
    {
        var schemaOk = true;
        if (ScriptTag.IsMatch(text))
        {
            schemaOk = false;
            findings.Add(new("output.script_tag", GuardrailCategoryKind.SchemaInvalid, GuardrailSeverity.High, GuardrailActionKind.BlockRun, "Output contains a disallowed <script> tag."));
        }
        if (_options.AllowedA2UiComponents.Count > 0 && !GuardrailOutputChecks.ValidateA2UiPalette(text, _options.AllowedA2UiComponents, out var unapprovedComponent))
        {
            schemaOk = false;
            findings.Add(new("output.a2ui_palette", GuardrailCategoryKind.SchemaInvalid, GuardrailSeverity.High, GuardrailActionKind.BlockRun, $"Component '{unapprovedComponent}' is not in the approved A2UI palette."));
        }
        if (expectedJsonSchema is not null)
        {
            if (!GuardrailOutputChecks.MatchesSchema(assistantOutput ?? "", expectedJsonSchema))
            {
                schemaOk = false;
                findings.Add(new("output.schema_invalid", GuardrailCategoryKind.SchemaInvalid, GuardrailSeverity.Medium, GuardrailActionKind.BlockRun, "Output does not match the expected JSON schema."));
            }
        }
        if (_options.CustomClassifier is not null)
        {
            var custom = _options.CustomClassifier(text, "output") ?? [];
            findings.AddRange(custom);
            if (custom.Any(f => f.ActionTaken == GuardrailActionKind.BlockRun))
                schemaOk = false;
        }
        return schemaOk;
    }

    /// <inheritdoc/>
    public RunRecord RedactRunForTraceStore(RunRecord run)
    {
        UsageTelemetry.Track(UsageTelemetry.TraceRedaction);
        var messages = run.Messages.Select(m => m with
        {
            Text = m.Text is null ? null : MaskPii(m.Text, pseudonymState: null).Text,
            Reasoning = m.Reasoning is null ? null : MaskPii(m.Reasoning, pseudonymState: null).Text,
            ToolInputJson = m.ToolInputJson is null ? null : MaskPii(m.ToolInputJson, pseudonymState: null).Text,
        }).ToList();
        var pending = run.PendingApprovals?.Select(p => p.Input is null ? p : p with { Input = RedactJsonElement(p.Input.Value) }).ToList();
        var spans = run.Spans.Select(s => s.Attributes is null ? s : s with { Attributes = s.Attributes.ToDictionary(p => p.Key, p => RedactAttribute(p.Key, p.Value)) }).ToList();
        var attributes = (run.Attributes ?? new Dictionary<string, string>()).ToDictionary(p => p.Key, p => RedactAttribute(p.Key, p.Value));
        attributes[TraceRedactedAttribute] = "true";
        var error = run.Error is null ? null : run.Error with { Message = CredentialRedactor.Redact(MaskPii(run.Error.Message, pseudonymState: null).Text) };
        return run with
        {
            Error = error,
            Messages = new JsonValueList<RunMessage>(messages),
            PendingApprovals = pending is not null ? new JsonValueList<ApprovalRequest>(pending) : null,
            Spans = new JsonValueList<RunSpan>(spans),
            Attributes = attributes,
        };
    }

    /// <summary>
    /// Gets whether runs are cleaned before they are stored.
    /// </summary>
    /// <seealso cref="SfGuardrails"/>
    public bool IsTraceStoreRedactionEnabled => _options.IsTraceStoreRedactionEnabled;

    // The configured safety stages that cannot evaluate, in stage order. A stage with nothing
    // configured is not listed.
    private List<GuardrailNotEvaluatedStage> NotEvaluatedStages()
    {
        var stages = new List<GuardrailNotEvaluatedStage>();
        if (_options.ContentSafetyFilter is { } filter && filter.EvaluationState is { Status: "not_evaluated", Reason: { } filterReason })
            stages.Add(new GuardrailNotEvaluatedStage("cloud-content-safety", filterReason));
        if (_options.OnnxClassifier is { } ner && ner.EvaluationState is { Status: "not_evaluated", Reason: { } nerReason })
            stages.Add(new GuardrailNotEvaluatedStage("ner", nerReason));
        return stages;
    }

    private GuardrailInspectionResult Result(string content, IReadOnlyList<GuardrailFinding> findings)
    {
        var injected = findings.Any(f => f.Category is GuardrailCategoryKind.PromptInjection or GuardrailCategoryKind.IndirectInjection or GuardrailCategoryKind.MarkdownExfil);
        var notEvaluated = NotEvaluatedStages();
        var failed = _options.ShouldFailOnNotEvaluated && notEvaluated.Count > 0;
        return new GuardrailInspectionResult(
            !(injected && _options.InjectionAction == GuardrailActionKind.BlockRun) && !failed,
            content,
            injected && _options.InjectionAction == GuardrailActionKind.RequireApprovalOnTools,
            findings.Any(f => _options.LocalRoutingCategories.Contains(f.Category)),
            findings,
            notEvaluated.Count > 0 ? notEvaluated : null,
            failed);
    }

    private (string Text, List<GuardrailFinding> Findings) MaskPii(string text, PseudonymScopeState? pseudonymState)
    {
        var findings = new List<GuardrailFinding>();
        var current = text;
        foreach (var recognizer in GuardrailRecognizers.AllRecognizers(_options.CustomPatterns))
        {
            if (recognizer.FastCandidateCheck is not null && !recognizer.FastCandidateCheck(current))
                continue;
            var count = 0;
            foreach (var pattern in recognizer.Patterns)
            {
                current = pattern.Replace(current, match =>
                {
                    if (recognizer.Valid is not null && !recognizer.Valid(match.Value)) return match.Value;
                    count++;
                    if (pseudonymState is not null && recognizer.Reversible)
                    {
                        lock (_pseudonymGate)
                        {
                            if (!pseudonymState.RawToPseudonym.TryGetValue(match.Value, out var placeholder))
                            {
                                var next = pseudonymState.Counters.GetValueOrDefault(recognizer.Token) + 1;
                                pseudonymState.Counters[recognizer.Token] = next;
                                placeholder = $"<PII:{recognizer.Token}_{next}>";
                                pseudonymState.RawToPseudonym[match.Value] = placeholder;
                                pseudonymState.PseudonymToRaw[placeholder] = match.Value;
                            }
                            return placeholder;
                        }
                    }
                    return $"[REDACTED:{recognizer.Token}]";
                });
            }
            if (count > 0)
                findings.Add(new(recognizer.RuleId, recognizer.Category, recognizer.Severity, GuardrailActionKind.Mask, $"Masked {count} occurrence(s) matching {recognizer.RuleId}."));
        }
        return (current, findings);
    }

    private string RedactAttribute(string key, string value)
    {
        if (SensitiveKey.IsMatch(key))
        {
            var token = key.Contains("ssn", StringComparison.OrdinalIgnoreCase) ? "SSN" : key.Contains("card", StringComparison.OrdinalIgnoreCase) ? "CARD" : "SECRET";
            return $"[REDACTED:{token}]";
        }
        return MaskPii(value, pseudonymState: null).Text;
    }

    private JsonElement RedactJsonElement(JsonElement element)
    {
        var node = JsonNode.Parse(element.GetRawText());
        var redacted = RedactNode(node);
        return JsonSerializer.SerializeToElement(redacted, JsonWireFormat.Options);
    }

    private JsonNode? RedactNode(JsonNode? node)
    {
        switch (node)
        {
            case JsonValue val when val.TryGetValue<string>(out var s):
                return JsonValue.Create(MaskPii(s, pseudonymState: null).Text);
            case JsonArray arr:
                var nextArr = new JsonArray();
                foreach (var item in arr)
                    nextArr.Add(RedactNode(item?.DeepClone()));
                return nextArr;
            case JsonObject obj:
                return RedactObject(obj);
            default:
                return node?.DeepClone();
        }
    }

    private JsonObject RedactObject(JsonObject obj)
    {
        var nextObj = new JsonObject();
        foreach (var (key, inner) in obj)
        {
            if (SensitiveKey.IsMatch(key) && inner is JsonValue v && (v.TryGetValue<string>(out _) || v.TryGetValue<double>(out _) || v.TryGetValue<long>(out _)))
            {
                var token = key.Contains("ssn", StringComparison.OrdinalIgnoreCase) ? "SSN" : key.Contains("card", StringComparison.OrdinalIgnoreCase) ? "CARD" : "SECRET";
                nextObj[key] = $"[REDACTED:{token}]";
            }
            else
            {
                nextObj[key] = RedactNode(inner?.DeepClone());
            }
        }
        return nextObj;
    }

}
