using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Per-run options for <see cref="SfRunner"/>, set with an object initializer.
/// </summary>
/// <seealso cref="UpdateHandler"/>
/// <seealso cref="OutputSchema"/>
/// <seealso cref="Output"/>
public sealed record RunOptions
{
    /// <summary>
    /// An identifier for the run. Default: <c>null</c>, which generates one.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public string? RunId { get; init; }

    /// <summary>
    /// The conversation thread. Default: <c>null</c>, for no thread.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public string? ThreadId { get; init; }

    /// <summary>
    /// Scope such as tenant or workspace. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public string? Scope { get; init; }

    /// <summary>
    /// The system prompt for this run. Default: <c>null</c>, which uses the runner's.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public string? Instructions { get; init; }

    /// <summary>
    /// <c>true</c> to neither read nor write the conversation store. Default: <c>null</c>, which
    /// means <c>false</c>.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public bool? IsEphemeral { get; init; }

    /// <summary>
    /// Model call settings for this run, merged over the runner's defaults. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public ModelCallSettings? CallSettings { get; init; }

    /// <summary>
    /// Callbacks for this run. They fire after the runner-level ones. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public UpdateHandler? UpdateHandler { get; init; }

    /// <summary>
    /// Emit <c>step.started</c> and <c>step.finished</c> for this run. Default: <c>null</c>, which
    /// uses the runner value (RG-11).
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public bool? ShouldEmitStepEvents { get; init; }

    /// <summary>
    /// Tools for this run only, added to the runner's tools (RG-13). Pass the same tools again
    /// when the run is resumed. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public IReadOnlyList<RunnerTool>? Tools { get; init; }

    /// <summary>
    /// Stop conditions for this run. They replace the runner's, and the default
    /// <c>IsStepCount(20)</c>. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public IReadOnlyList<StopCondition>? StopWhen { get; init; }

    /// <summary>
    /// What the final answer must be for this run. It replaces the runner's. Default: <c>null</c>,
    /// which uses the runner's.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public OutputSchema? OutputSchema { get; init; }

    /// <summary>
    /// Strict structured output for this run. It replaces the runner's. Default: <c>null</c>,
    /// which uses the runner's.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public bool? IsStrictOutput { get; init; }

    /// <summary>
    /// Time limits for this run. They replace the runner's field by field. Default: <c>null</c>,
    /// which uses the runner's.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public RunTimeouts? Timeout { get; init; }

    /// <summary>
    /// <c>true</c> fills <c>RunUsage.Raw</c> on each step with the provider's usage object.
    /// Default: <c>null</c>, which uses the runner's.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public bool? ShouldIncludeRawUsage { get; init; }

    /// <summary>
    /// Values for the loop's hooks and callbacks, such as the signed-in user: <c>StopWhen</c>,
    /// <c>PrepareStep</c>, <c>ToolApproval</c>, dynamic descriptions, <c>OnStart</c> and
    /// <c>OnStepStart</c>. Tools do not get it. It is never recorded, traced or stored with a
    /// paused run; a resume takes it again. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public object? RuntimeContext { get; init; }

    /// <summary>
    /// One entry per tool, by tool name: passed to that tool as
    /// <c>ToolExecutionContext.Context</c>. A tool with a <c>ContextSchemaJson</c> has its entry
    /// checked when the run starts (<c>runner.context_invalid</c>). It is never recorded, traced
    /// or stored with a paused run; a resume takes it again. Default: <c>null</c>.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public IReadOnlyDictionary<string, JsonElement>? ToolsContext { get; init; }

    /// <summary>
    /// Runs before each model call of this run and may change it. It replaces the runner's.
    /// Default: <c>null</c>, which uses the runner's.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public PrepareStep? PrepareStep { get; init; }

    /// <summary>
    /// The only tools offered in this run, by name. A call to another tool is handled like a call
    /// to an unknown tool. Default: <c>null</c>, for all tools.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public IReadOnlyList<string>? ActiveTools { get; init; }

    /// <summary>
    /// Decides, before each tool call runs, whether it runs, waits for a person or is denied. It
    /// replaces the runner's. Default: <c>null</c>, which uses the runner's.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public ToolApproval? ToolApproval { get; init; }

    /// <summary>
    /// How many tool handlers of one step run at once. At least 1; <c>int.MaxValue</c> for no
    /// limit. Default: <c>null</c>, which uses the runner's (1).
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public int? ToolCallConcurrency { get; init; }

    /// <summary>
    /// Called once for a call to an unknown or inactive tool, or with invalid input. It replaces
    /// the runner's. Default: <c>null</c>, which uses the runner's.
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public RepairToolCall? RepairToolCall { get; init; }

    /// <summary>
    /// Whether this run's telemetry records the prompt and the tool arguments. It overrides <see
    /// cref="TelemetryOptions.ShouldRecordInputs"/>. Default: <c>null</c>, which uses the runner's
    /// (off).
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public bool? ShouldRecordInputs { get; init; }

    /// <summary>
    /// Whether this run's telemetry records the answer and the tool results. It overrides <see
    /// cref="TelemetryOptions.ShouldRecordOutputs"/>. Default: <c>null</c>, which uses the
    /// runner's (off).
    /// </summary>
    /// <seealso cref="RunOptions"/>
    public bool? ShouldRecordOutputs { get; init; }
}
