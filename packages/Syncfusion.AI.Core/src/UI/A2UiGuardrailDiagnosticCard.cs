using System.Text;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// A diagnostic card for a UI error: the policy card plus an id, a summary and a remediation.
/// </summary>
/// <param name="Id">
/// The card, derived from the error so the same error gets the same id.
/// </param>
/// <param name="ErrorType">
/// <c>validation_error</c>, <c>schema_error</c> or <c>render_error</c>.
/// </param>
/// <param name="SurfaceId">
/// The surface that failed.
/// </param>
/// <param name="DisallowedComponentType">
/// The component type that is not allowed, or an empty string.
/// </param>
/// <param name="Summary">
/// What went wrong.
/// </param>
/// <param name="Remediation">
/// How to fix it.
/// </param>
/// <param name="RuleId">
/// The guardrail rule that matched.
/// </param>
/// <seealso cref="A2UiInjectionResult"/>
/// <seealso cref="A2UiGuardrailInjection"/>
public sealed record A2UiGuardrailDiagnosticCard(
    string Id, string ErrorType, string SurfaceId, string DisallowedComponentType, string Summary, string Remediation, string RuleId);
