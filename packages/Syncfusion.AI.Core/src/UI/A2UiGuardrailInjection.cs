using System.Security.Cryptography;
using System.Text;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// Turns a UI error into a deduplicated guardrail span, finding and diagnostic card on a run
/// record.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
/// using System.Text.Json.Nodes;
///
/// var turn = new ModelTurn(Text: "Rome.");
/// var runner = new SfRunner(new DelegateProvider { Complete = (messages, tools, ct) =&gt;
/// Task.FromResult(turn) });
/// var run = await runner.RunAsync("Capital of Italy?");
///
/// var result = A2UiGuardrailInjection.Inject(
///     run, new InvalidOperationException("Unknown component"), new A2UiInjectionOptions {
/// SurfaceId = "main" });
/// Console.WriteLine(result.GetType().Name); // A2UiInjectionResult
/// </code>
/// </example>
/// <seealso cref="A2UiCatalogRegistry"/>
public static class A2UiGuardrailInjection
{
    private const string Sig = "sf.ai.a2ui.signature";
    private const string Occ = "sf.ai.a2ui.occurrences";

    private static string ErrorTypeOf(string ruleId) => ruleId switch
    {
        "a2ui.catalog.whitelist" => "validation_error",
        "a2ui.schema.invalid" => "schema_error",
        _ => "render_error",
    };

    private static string SeverityOf(GuardrailSeverity severity) => severity switch
    {
        GuardrailSeverity.Low or GuardrailSeverity.Medium => "warning",
        GuardrailSeverity.Critical => "critical",
        _ => "error",
    };

    private static string RemediationOf(string errorType) => errorType switch
    {
        "validation_error" => "Verify the component type is in the approved catalog and its prop types are valid.",
        "schema_error" => "Update the surface content to match the A2UI schema.",
        _ => "Check the component for runtime exceptions and the props it receives.",
    };

    /// <summary>
    /// Builds the diagnostic card for a guardrail record.
    /// </summary>
    /// <param name="record">
    /// The guardrail record.
    /// </param>
    /// <param name="errorType">
    /// <c>validation_error</c>, <c>schema_error</c> or <c>render_error</c>.
    /// </param>
    /// <param name="cardId">
    /// The card's id.
    /// </param>
    /// <seealso cref="A2UiGuardrailInjection"/>
    /// <seealso cref="A2UiGuardrailDiagnosticCard"/>
    /// <seealso cref="A2UiGuardrailErrorRecord"/>
    public static A2UiGuardrailDiagnosticCard GenerateDiagnosticCard(A2UiGuardrailErrorRecord record, string errorType, string cardId) =>
        new(cardId, errorType, record.SurfaceId, record.DiagnosticCard.DisallowedComponentType, record.GuardrailFinding.Description, RemediationOf(errorType), record.DiagnosticCard.RuleId);

    /// <summary>
    /// Adds a UI error to a run as a guardrail span and finding. The same error again (same type,
    /// component, surface and reason)
    /// raises <c>sf.ai.a2ui.occurrences</c> on the first span and adds nothing else. The given run
    /// is not changed.
    /// </summary>
    /// <param name="run">
    /// The run. It is not changed.
    /// </param>
    /// <param name="errorInput">
    /// The error: a text, an exception, or an object with <c>code</c>, <c>message</c> and
    /// <c>componentType</c>.
    /// </param>
    /// <param name="settings">
    /// The surface, component stack, failed component, source and time, or <c>null</c> for the
    /// defaults.
    /// </param>
    /// <seealso cref="A2UiGuardrailInjection"/>
    /// <seealso cref="A2UiInjectionResult"/>
    /// <seealso cref="A2UiInjectionOptions"/>
    public static A2UiInjectionResult Inject(RunRecord run, object? errorInput, A2UiInjectionOptions? settings = null)
    {
        settings ??= new A2UiInjectionOptions();
        var surfaceId = settings.SurfaceId;
        var componentStack = settings.ComponentStack;
        var component = settings.Component;
        var source = settings.Source;
        var timestamp = settings.Timestamp;
        var record = A2UiErrorGuardrailBridge.Record(run.Id, errorInput, surfaceId, componentStack);
        var errorType = ErrorTypeOf(record.GuardrailFinding.RuleId);
        var componentName = component ?? (string.IsNullOrEmpty(record.DiagnosticCard.DisallowedComponentType) ? "unknown" : record.DiagnosticCard.DisallowedComponentType);
        var text = $"{errorType}|{componentName}|{surfaceId}|{record.GuardrailFinding.Description}";
        var signature = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..8].ToLowerInvariant();
        var cardId = $"diag-{signature}";
        var card = GenerateDiagnosticCard(record, errorType, cardId);
        var spans = run.Spans.ToList();
        var existing = spans.FindIndex(s => s.Kind == RunSpanKind.Guardrail && s.Attributes is not null && s.Attributes.TryGetValue(Sig, out var v) && v == signature);
        if (existing >= 0)
        {
            var prior = spans[existing];
            var attrs = new Dictionary<string, string>(prior.Attributes!);
            attrs[Occ] = (int.Parse(attrs.GetValueOrDefault(Occ, "1")) + 1).ToString();
            spans[existing] = prior with { Attributes = attrs };
            return new A2UiInjectionResult(run with { Spans = spans }, card, spans[existing], true);
        }
        var span = record.GuardrailSpan with
        {
            StartOrdinal = spans.Count,
            Attributes = new Dictionary<string, string>
            {
                [Sig] = signature,
                ["sf.ai.a2ui.errorType"] = errorType,
                ["sf.ai.a2ui.severity"] = SeverityOf(record.GuardrailFinding.Severity),
                ["sf.ai.a2ui.component"] = componentName,
                ["sf.ai.a2ui.source"] = source ?? (errorType == "schema_error" ? "schema" : "renderer"),
                ["sf.ai.a2ui.timestamp"] = timestamp ?? DateTime.UtcNow.ToString("O"),
                ["sf.ai.a2ui.diagnosticCardId"] = cardId,
                [Occ] = "1",
            },
        };
        var findings = (run.GuardrailFindings ?? []).Append(record.GuardrailFinding).ToList();
        return new A2UiInjectionResult(run with { Spans = spans.Append(span).ToList(), GuardrailFindings = findings }, card, span, false);
    }
}
