using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The ui members of <see cref="SfRunner"/>.
/// </summary>
/// <seealso cref="RunOptions"/>
public sealed partial class SfRunner
{
    private void ApplyUiDefinitions(RunState run, IReadOnlyList<UIDefinition> definitions)
    {
        foreach (var def in definitions)
        {
            var blockedComponent = FindDisallowedComponent(def);
            if (blockedComponent is not null)
            {
                run.AddSpan(RunSpanKind.Guardrail, RunSpanState.Error);
                run.Findings.Add(new GuardrailFinding(
                    "a2ui.catalog.whitelist",
                    GuardrailCategoryKind.SchemaInvalid,
                    GuardrailSeverity.High,
                    GuardrailActionKind.Sanitize,
                    $"Blocked unapproved A2UI component '{blockedComponent}' on surface '{def.SurfaceId}'."));
                continue;
            }
            run.UiDefinitions.Add(def);
        }
    }

    private string? FindDisallowedComponent(UIDefinition def)
    {
        foreach (var msg in def.Messages)
        {
            var raw = msg.GetRawText();
            if (raw.Contains("<script", StringComparison.OrdinalIgnoreCase))
                return "<script>";
            if (_a2uiPalette is null)
                continue;
            if (msg.ValueKind == JsonValueKind.Object
                && msg.TryGetProperty("updateComponents", out var uc)
                && uc.ValueKind == JsonValueKind.Object
                && uc.TryGetProperty("components", out var comps)
                && comps.ValueKind == JsonValueKind.Array)
            {
                foreach (var comp in comps.EnumerateArray())
                {
                    if (comp.ValueKind != JsonValueKind.Object)
                        continue;
                    var compType = comp.TryGetProperty("componentType", out var ctEl) && ctEl.ValueKind == JsonValueKind.String
                        ? ctEl.GetString() ?? ""
                        : comp.TryGetProperty("component", out var compEl) && compEl.ValueKind == JsonValueKind.String
                            ? compEl.GetString() ?? ""
                            : "";
                    if (!string.IsNullOrEmpty(compType) && !_a2uiPalette.IsComponentAllowed(compType))
                        return compType;
                }
            }
        }
        return null;
    }
}
