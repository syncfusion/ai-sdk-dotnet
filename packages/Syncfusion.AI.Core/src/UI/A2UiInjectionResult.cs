using System.Text;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// The outcome of <see cref="A2UiGuardrailInjection.Inject"/>.
/// </summary>
/// <param name="Run">
/// A copy of the run with the error added.
/// </param>
/// <param name="Card">
/// The diagnostic card.
/// </param>
/// <param name="Span">
/// The guardrail span that records the error.
/// </param>
/// <param name="IsDuplicate">
/// <c>true</c> when the same error was already on the run, so only its occurrence count went up.
/// </param>
/// <seealso cref="A2UiGuardrailDiagnosticCard"/>
/// <seealso cref="A2UiGuardrailInjection"/>
public sealed record A2UiInjectionResult(RunRecord Run, A2UiGuardrailDiagnosticCard Card, RunSpan Span, bool IsDuplicate);
