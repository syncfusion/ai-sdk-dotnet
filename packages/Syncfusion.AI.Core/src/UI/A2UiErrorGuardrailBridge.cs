using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// Turns a UI render error into a guardrail record, so it appears in the run's trace.
/// </summary>
/// <remarks>
/// The bridge never throws. Whatever the error looks like, it produces a record with a safe
/// message.
/// </remarks>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
/// using System.Text.Json.Nodes;
///
/// var record = A2UiErrorGuardrailBridge.Record(
///     "run-1", new InvalidOperationException("Unknown component"), surfaceId: "main");
/// Console.WriteLine(record.SurfaceId); // main
/// Console.WriteLine(record.GuardrailFinding.Severity); // Medium
/// </code>
/// </example>
/// <seealso cref="A2UiGuardrailErrorRecord"/>
public static class A2UiErrorGuardrailBridge
{
    /// <summary>
    /// Creates a guardrail record for a render error.
    /// </summary>
    /// <param name="runId">
    /// The run the UI belongs to.
    /// </param>
    /// <param name="errorInput">
    /// The error: a text, an exception, or an object with <c>code</c>, <c>message</c> and
    /// <c>componentType</c>.
    /// </param>
    /// <param name="surfaceId">
    /// The surface. Defaults to <c>default-surface</c>.
    /// </param>
    /// <param name="componentStack">
    /// The component stack from the UI framework, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The record. An unknown component error gets the rule <c>a2ui.catalog.whitelist</c>; a schema
    /// error gets <c>a2ui.schema.invalid</c>; any other error gets <c>a2ui.render.failure</c>.
    /// </returns>
    /// <seealso cref="A2UiErrorGuardrailBridge"/>
    /// <seealso cref="A2UiGuardrailErrorRecord"/>
    public static A2UiGuardrailErrorRecord Record(
        string runId,
        object? errorInput,
        string surfaceId = "default-surface",
        string? componentStack = null)
    {
        var ruleId = "a2ui.render.failure";
        var severity = GuardrailSeverity.Medium;
        var disallowedType = "unknown";
        var safeReason = $"A2UI surface '{surfaceId}' reported a render error.";

        if (errorInput is string plainStr)
        {
            var trimmed = plainStr.Trim();
            if (trimmed.StartsWith("Unknown component type", StringComparison.OrdinalIgnoreCase))
            {
                ruleId = "a2ui.catalog.whitelist";
                severity = GuardrailSeverity.High;
                var idx = trimmed.IndexOf(':');
                disallowedType = idx >= 0 ? trimmed[(idx + 1)..].Trim() : "unknown";
                safeReason = $"Blocked unapproved A2UI component '{disallowedType}' on surface '{surfaceId}'.";
            }
            else
            {
                safeReason = trimmed;
            }
        }
        else if (errorInput is Exception)
        {
            ruleId = "a2ui.render.failure";
            severity = GuardrailSeverity.Medium;
            safeReason = string.IsNullOrWhiteSpace(componentStack)
                ? $"A2UI component boundary caught an exception on surface '{surfaceId}'."
                : $"A2UI component boundary caught an exception on surface '{surfaceId}' ({componentStack.Trim().Split('\n')[0]}).";
        }
        else if (errorInput is not null)
        {
            try
            {
                var json = errorInput is JsonElement je ? je.GetRawText() : JsonSerializer.Serialize(errorInput);
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    var code = doc.RootElement.TryGetProperty("code", out var cEl)
                        ? cEl.GetString()
                        : doc.RootElement.TryGetProperty("Code", out var cEl2) ? cEl2.GetString() : null;
                    var msg = doc.RootElement.TryGetProperty("message", out var mEl)
                        ? mEl.GetString()
                        : doc.RootElement.TryGetProperty("Message", out var mEl2) ? mEl2.GetString() : null;
                    var comp = doc.RootElement.TryGetProperty("componentType", out var ctEl)
                        ? ctEl.GetString()
                        : doc.RootElement.TryGetProperty("component", out var compEl) ? compEl.GetString() : null;

                    if (!string.IsNullOrEmpty(comp))
                        disallowedType = comp!;

                    var normCode = (code ?? "").Trim().ToUpperInvariant();
                    if (normCode is "UNKNOWN_COMPONENT_TYPE" or "UNSUPPORTED_COMPONENT")
                    {
                        ruleId = "a2ui.catalog.whitelist";
                        severity = GuardrailSeverity.High;
                        safeReason = msg ?? $"Blocked unapproved A2UI component '{disallowedType}' on surface '{surfaceId}'.";
                    }
                    else
                    {
                        ruleId = "a2ui.schema.invalid";
                        severity = GuardrailSeverity.High;
                        safeReason = msg ?? $"A2UI schema validation failed ('{normCode}') on surface '{surfaceId}'.";
                    }
                }
            }
            catch
            {
                // Never throw from error bridge
            }
        }

        var span = new RunSpan(RunSpanKind.Guardrail, 0, RunSpanState.Error);
        var finding = new GuardrailFinding(ruleId, GuardrailCategoryKind.SchemaInvalid, severity, GuardrailActionKind.Sanitize, safeReason);
        var card = new A2UiPolicyDiagnosticCard(surfaceId, disallowedType, safeReason);
        return new A2UiGuardrailErrorRecord(runId ?? "run-1", surfaceId, span, finding, card);
    }
}
