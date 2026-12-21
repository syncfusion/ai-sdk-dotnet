using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// The record created when a generated UI fails to render or is blocked.
/// </summary>
/// <param name="RunId">
/// The run the UI belongs to.
/// </param>
/// <param name="SurfaceId">
/// The surface that failed.
/// </param>
/// <param name="GuardrailSpan">
/// The trace span to add to the run.
/// </param>
/// <param name="GuardrailFinding">
/// The guardrail finding to add to the run.
/// </param>
/// <param name="DiagnosticCard">
/// The explanation to show the user.
/// </param>
/// <seealso cref="A2UiErrorGuardrailBridge"/>
public sealed record A2UiGuardrailErrorRecord(
    string RunId,
    string SurfaceId,
    RunSpan GuardrailSpan,
    GuardrailFinding GuardrailFinding,
    A2UiPolicyDiagnosticCard DiagnosticCard);
