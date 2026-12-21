using System.Text.Json;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Describes a tool the model may call: its name, input schema and safety settings.
    /// </summary>
    /// <param name="Name">
    /// Unique tool name.
    /// </param>
    /// <param name="Description">
    /// Explanation shown to the model.
    /// </param>
    /// <param name="InputSchemaJson">
    /// JSON Schema of the tool input, as a string.
    /// </param>
    /// <param name="RequiresApproval">
    /// <c>true</c> when a person must approve each call. For a decision per call, set
    /// <paramref name="RequiresApprovalWhen"/>. Defaults to <c>false</c>.
    /// </param>
    /// <param name="Kind">
    /// The tool kind. Defaults to <see cref="ToolKind.General"/>.
    /// </param>
    /// <param name="ExpectedBaseStateHash">
    /// State hash the caller expects, used to detect a stale control. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ControlId">
    /// Identifier of the UI control the tool acts on. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Mutability">
    /// How the tool changes state, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="CurrentStateHash">
    /// Current state hash of the control. Defaults to <c>null</c>.
    /// </param>
    /// <param name="ShouldDeferLoading">
    /// <c>true</c> to hide the tool from the model until it is searched for. Defaults to
    /// <c>false</c>.
    /// </param>
    /// <param name="Reversibility">
    /// Whether the effect can be undone, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="CompensatingToolName">
    /// Name of the tool that undoes this one, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="IsReadOnlyHint">
    /// <c>true</c> when the tool only reads; a read-only tool is exempt from the low-confidence
    /// review gate. Defaults to <c>null</c>.
    /// </param>
    /// <param name="IsInputStrict">
    /// <c>false</c> to skip the check of this tool's arguments against
    /// <paramref name="InputSchemaJson"/>. <c>null</c> (the default) checks them.
    /// </param>
    /// <seealso cref="ToolCall"/>
    /// <param name="OnDenied">
    /// Runs with the tool input when a person denies the call, or <c>null</c>. Use it to cancel
    /// work started elsewhere. Errors it throws, other than cancellation, are ignored.
    /// </param>
    /// <param name="RequiresApprovalWhen">
    /// Decides per call whether a person must approve it, or <c>null</c> to use
    /// <paramref name="RequiresApproval"/>. A throw fails the run with
    /// <c>runner.step_hook_failed</c>. Applies when <paramref name="RequiresApproval"/> is
    /// <c>false</c>.
    /// </param>
    /// <param name="ContextSchemaJson">
    /// A JSON Schema, in the tool-argument subset, for this tool's entry of the run's
    /// <c>ToolsContext</c>. Checked when a run starts (<c>runner.context_invalid</c>). Defaults to
    /// <c>null</c>, which does not check it.
    /// </param>
    /// <param name="InputExamples">
    /// Example inputs of the tool. Each is checked against <paramref name="InputSchemaJson"/> when
    /// the runner is built (<c>tool.schema_invalid</c>). Anthropic gets them as
    /// <c>input_examples</c>; other providers get them appended to the description. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <param name="DescriptionFactory">
    /// Writes the description before each model call that offers the tool, in place of
    /// <paramref name="Description"/>. A throw fails the run with <c>runner.step_hook_failed</c>.
    /// Defaults to <c>null</c>.
    /// </param>
    /// <param name="ToModelOutput">
    /// Turns the handler's result into what the model reads, in place of the default serialization.
    /// A throw is a tool error. Defaults to <c>null</c>.
    /// </param>
    public sealed record ToolDeclaration(
        string Name,
        string Description,
        string InputSchemaJson,
[property: System.Text.Json.Serialization.JsonPropertyName("needsApproval")] bool RequiresApproval = false,
        ToolKind Kind = ToolKind.General,
        string? ExpectedBaseStateHash = null,
        string? ControlId = null,
        string? Mutability = null,
        string? CurrentStateHash = null,
[property: System.Text.Json.Serialization.JsonPropertyName("deferLoading")] bool ShouldDeferLoading = false,
        [property: JsonPropertyName("toolReversibility")] ToolReversibilityKind? Reversibility = null,
        string? CompensatingToolName = null,
        [property: JsonIgnore] Func<string, CancellationToken, Task>? OnDenied = null,
        bool? IsReadOnlyHint = null,
        [property: JsonPropertyName("strictToolInputs"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? IsInputStrict = null,
        [property: JsonIgnore] NeedsApprovalPredicate? RequiresApprovalWhen = null,
        [property: JsonIgnore] string? ContextSchemaJson = null,
        [property: JsonIgnore] IReadOnlyList<JsonElement>? InputExamples = null,
        [property: JsonIgnore] DescriptionFactory? DescriptionFactory = null,
        [property: JsonIgnore] ToModelOutput? ToModelOutput = null);
}
