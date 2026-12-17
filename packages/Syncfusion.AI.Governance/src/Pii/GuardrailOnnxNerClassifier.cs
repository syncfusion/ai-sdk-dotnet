using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Pluggable ONNX Runtime NER / local classifier bridge for air-gapped unstructured PII detection.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Governance;
///
/// // A stand-in for the model, so the example needs no model file.
/// var classifier = new GuardrailOnnxNerClassifier(
///     inferenceFn: _ =&gt; [("PERSON", "Ada Lovelace", 0.93)]);
///
/// var findings = classifier.Classify("Ada Lovelace wrote the first program.");
/// Console.WriteLine(findings.Count); // 1
/// Console.WriteLine(findings[0].Category); // Pii
/// </code>
/// </example>
/// <seealso cref="IGuardrailNerClassifier"/>
public sealed class GuardrailOnnxNerClassifier : IGuardrailNerClassifier
{
    private readonly Func<string, IReadOnlyList<(string EntityType, string Value, double Confidence)>>? _inferenceFn;
    private readonly double _minConfidence;

    /// <summary>
    /// Creates the classifier.
    /// </summary>
    /// <param name="inferenceFn">
    /// Runs the model and returns entities with type, value and confidence, or <c>null</c> to use
    /// simple rules.
    /// </param>
    /// <param name="minConfidence">
    /// The lowest confidence that counts. The default is 0.75.
    /// </param>
    /// <seealso cref="GuardrailContentSafetyCloudAdapter"/>
    public GuardrailOnnxNerClassifier(
        Func<string, IReadOnlyList<(string EntityType, string Value, double Confidence)>>? inferenceFn = null,
        double minConfidence = 0.75)
    {
        _inferenceFn = inferenceFn;
        _minConfidence = minConfidence;
    }

    /// <summary>
    /// Gets whether a model ran. Without an inference function the classifier uses built-in rules,
    /// which is <c>not_evaluated</c> with the reason <c>rules_fallback</c>.
    /// </summary>
    /// <seealso cref="GuardrailOnnxNerClassifier"/>
    /// <seealso cref="GuardrailEvaluationState"/>
    public GuardrailEvaluationState EvaluationState =>
        _inferenceFn is not null ? GuardrailEvaluationState.Evaluated : GuardrailEvaluationState.CreateNotEvaluated(GuardrailNotEvaluatedCodes.RulesFallback);

    /// <summary>
    /// Finds personal data in a text.
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <param name="stage">
    /// The stage of the call, such as <c>input</c>. The default is <c>input</c>.
    /// </param>
    /// <returns>
    /// The findings.
    /// </returns>
    /// <seealso cref="GuardrailOnnxNerClassifier"/>
    public IReadOnlyList<GuardrailFinding> Classify(string text, string stage = "input")
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        var rawEntities = _inferenceFn is not null
            ? _inferenceFn(text)
            : DefaultHeuristicNer(text);

        var findings = new List<GuardrailFinding>();
        foreach (var (entityType, value, confidence) in rawEntities)
        {
            if (confidence < _minConfidence) continue;
            // The finding names the entity type and where it is, never the value itself.
            var start = string.IsNullOrEmpty(value) ? -1 : text.IndexOf(value, StringComparison.Ordinal);
            var at = start < 0 ? "" : $" at offsets {start}-{start + value.Length}";
            findings.Add(new GuardrailFinding(
                $"{(_inferenceFn is not null ? "onnx" : "rules")}.ner.{entityType.ToLowerInvariant()}",
                GuardrailCategoryKind.PII,
                GuardrailSeverity.Medium,
                GuardrailActionKind.Mask,
                $"Detected {entityType} entity{at} ({confidence:F2}) at {stage}."));
        }
        return findings;
    }

    private static IReadOnlyList<(string EntityType, string Value, double Confidence)> DefaultHeuristicNer(string text)
    {
        var list = new List<(string, string, double)>();
        foreach (Match m in Regex.Matches(text, @"\b(?:Mr\.|Ms\.|Dr\.)\s+[A-Z][a-z]+(?:\s+[A-Z][a-z]+)?\b"))
            list.Add(("PERSON", m.Value, 0.85));
        return list;
    }
}
