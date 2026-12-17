using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Finds personal data with a machine-learning model that runs on the device.
/// </summary>
/// <seealso cref="GuardrailOnnxNerClassifier"/>
/// <seealso cref="GuardrailOptions"/>
public interface IGuardrailNerClassifier
{
    /// <summary>
    /// Finds personal data in a text.
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <param name="stage">
    /// The stage of the call, such as <c>input</c>.
    /// </param>
    /// <returns>
    /// The findings.
    /// </returns>
    /// <seealso cref="IGuardrailNerClassifier"/>
    IReadOnlyList<GuardrailFinding> Classify(string text, string stage);

    /// <summary>
    /// Gets whether the classifier ran a model or fell back to built-in rules. A classifier that
    /// does not override it counts as evaluated.
    /// </summary>
    /// <seealso cref="IGuardrailNerClassifier"/>
    /// <seealso cref="GuardrailEvaluationState"/>
    GuardrailEvaluationState EvaluationState => GuardrailEvaluationState.Evaluated;
}
