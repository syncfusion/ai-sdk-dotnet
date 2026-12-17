using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Reflection;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Checks that generated UI uses only allowed components and contains no raw script tags.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
/// using Syncfusion.AI.Diagnostics;
///
/// var turn = new ModelTurn(Text: "Rome.");
/// var runner = new SfRunner(new DelegateProvider { Complete = (messages, tools, ct) =&gt;
/// Task.FromResult(turn) });
/// var run = await runner.RunAsync("Capital of Italy?");
///
/// var result = new A2UiPaletteComplianceScorer().Score(run);
/// Console.WriteLine($"{result.HasPassed} {result.Score}"); // True 1
/// </code>
/// </example>
/// <seealso cref="IEvalScorer"/>
public sealed class A2UiPaletteComplianceScorer : IEvalScorer
{
    /// <summary>
    /// The components that are allowed when the context gives no list.
    /// </summary>
    /// <seealso cref="A2UiPaletteComplianceScorer"/>
    public static readonly IReadOnlySet<string> DefaultApprovedPalette = new HashSet<string>(StringComparer.Ordinal)
    {
        "SfGrid", "SfDataGrid", "SfSpreadsheet", "SfChart", "SfAccumulationChart",
        "SfGantt", "SfScheduler", "SfKanban", "SfCard", "SfButton", "SfBadge",
        "SfNumericTextBox", "SfDropDownList", "SfTextBox", "SfCheckBox", "SfSwitch",
        "Text", "Image", "Icon", "Video", "AudioPlayer", "Row", "Column", "List",
        "Card", "Tabs", "Modal", "Divider", "Button", "TextField", "CheckBox",
        "ChoicePicker", "Slider", "DateTimeInput",
        "SyncfusionDataGrid", "SyncfusionTreeGrid", "SyncfusionChart", "Syncfusion3DChart",
        "SyncfusionHeatMap", "SyncfusionMaps", "SyncfusionScheduler", "SyncfusionGanttChart",
        "SyncfusionCalendar", "SyncfusionDatePicker", "SyncfusionDateRangePicker", "SyncfusionDateTimePicker",
        "SyncfusionTimePicker", "SyncfusionButton", "SyncfusionDropDownButton", "SyncfusionSplitButton",
        "SyncfusionProgressButton", "SyncfusionSpeedDial", "SyncfusionFloatingActionButton", "SyncfusionChipList",
        "SyncfusionCheckBox", "SyncfusionRadioButton", "SyncfusionSwitch", "SyncfusionTreeView",
        "SyncfusionBarcodeGenerator", "SyncfusionQRCode", "SyncfusionDataMatrix", "SyncfusionRichTextEditor",
        "SyncfusionPdfViewer", "SyncfusionDiagram", "SyncfusionKanban", "SyncfusionAccordion",
        "SyncfusionBlockEditor", "SyncfusionDropDownList", "SyncfusionComboBox", "SyncfusionMultiSelect",
        "SyncfusionTextBox", "SyncfusionTextArea", "SyncfusionNumericTextBox", "SyncfusionMaskedTextBox",
        "SyncfusionColorPicker", "SyncfusionSlider", "SyncfusionOTPInput", "SyncfusionRating",
        "SyncfusionSignature", "SyncfusionSpeechToText", "SyncfusionUploader", "SyncfusionToast",
        "SyncfusionMessage", "SyncfusionBadge", "SyncfusionSpinner", "SyncfusionSkeleton",
        "SyncfusionAvatar", "SyncfusionListView", "SyncfusionCard", "SyncfusionAppBar",
        "SyncfusionTabs", "SyncfusionStepper", "SyncfusionToolbar", "SyncfusionMenu",
        "SyncfusionBreadcrumb", "SyncfusionSpreadsheet", "SyncfusionInPlaceEditor", "SyncfusionQueryBuilder",
        "SyncfusionPager", "SyncfusionDocumentEditorContainer",
        // MAUI-specific registered wire names (Syncfusion.Maui.A2UI)
        "SyncfusionAutocomplete", "SyncfusionAvatarView", "SyncfusionBadgeView", "SyncfusionBusyIndicator",
        "SyncfusionCardLayout", "SyncfusionCardView", "SyncfusionCarousel", "SyncfusionCartesianChart",
        "SyncfusionChipGroup", "SyncfusionCircularProgressBar", "SyncfusionDataForm", "SyncfusionDateTimeRangeSelector",
        "SyncfusionDateTimeRangeSlider", "SyncfusionDateTimeSlider", "SyncfusionDigitalGauge", "SyncfusionEffectsView",
        "SyncfusionImageEditor", "SyncfusionLinearGauge", "SyncfusionLinearProgressBar", "SyncfusionMaskedEntry",
        "SyncfusionNavigationDrawer", "SyncfusionNumericEntry", "SyncfusionPicker", "SyncfusionPieChart",
        "SyncfusionPopup", "SyncfusionRadialGauge", "SyncfusionRangeSelector", "SyncfusionRangeSlider",
        "SyncfusionRotator", "SyncfusionSegmented", "SyncfusionShimmer", "SyncfusionStepProgressBar",
        "SyncfusionTabView", "SyncfusionTextInputLayout", "SyncfusionTreeMap",
    };

    /// <inheritdoc/>
    public string ScorerId => "A2UiPaletteComplianceScorer";

    /// <inheritdoc/>
    public EvalScoreResult Score(RunRecord produced, EvalScorerContext? context = null)
    {
        var serialized = JsonSerializer.Serialize(produced, new JsonSerializerOptions(JsonWireFormat.Options)
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        });
        if (serialized.Contains("<script", StringComparison.OrdinalIgnoreCase))
            return new EvalScoreResult(ScorerId, false, 0.0, "Raw <script> tag detected in run payload.");

        var palette = context?.AllowedA2UiComponents ?? DefaultApprovedPalette;
        return CheckComponentsAttribute(produced, palette)
            ?? CheckUiDefinitions(produced, palette)
            ?? new EvalScoreResult(ScorerId, true, 1.0);
    }

    // The failing result for a component in the a2ui.components attribute, or null when all pass.
    private EvalScoreResult? CheckComponentsAttribute(RunRecord produced, IReadOnlySet<string> palette)
    {
        if (produced.Attributes is not null && produced.Attributes.TryGetValue("sf.ai.a2ui.components", out var compsCsv))
        {
            foreach (var comp in compsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!palette.Contains(comp))
                    return new EvalScoreResult(ScorerId, false, 0.0, $"Disallowed A2UI component '{comp}' is not in approved palette.");
            }
        }
        return null;
    }

    // The failing result for a component in the run's uiDefinitions, or null when all are approved.
    private EvalScoreResult? CheckUiDefinitions(RunRecord produced, IReadOnlySet<string> palette)
    {
        foreach (var surface in produced.UIDefinitions ?? [])
        {
            foreach (var msg in surface.Messages ?? [])
            {
                if (msg.ValueKind == JsonValueKind.Object
                    && msg.TryGetProperty("updateComponents", out var uc)
                    && uc.ValueKind == JsonValueKind.Object
                    && uc.TryGetProperty("components", out var comps)
                    && comps.ValueKind == JsonValueKind.Array)
                {
                    foreach (var comp in comps.EnumerateArray())
                    {
                        if (comp.ValueKind != JsonValueKind.Object) continue;
                        var compType = ComponentType(comp);
                        if (!string.IsNullOrEmpty(compType) && !palette.Contains(compType!))
                            return new EvalScoreResult(ScorerId, false, 0.0, $"Disallowed A2UI component '{compType}' in uiDefinitions.");
                    }
                }
            }
        }
        return null;
    }

    private static string? ComponentType(JsonElement comp) =>
        comp.TryGetProperty("componentType", out var ctEl) && ctEl.ValueKind == JsonValueKind.String
            ? ctEl.GetString()
            : comp.TryGetProperty("component", out var compEl) && compEl.ValueKind == JsonValueKind.String
                ? compEl.GetString()
                : null;
}
