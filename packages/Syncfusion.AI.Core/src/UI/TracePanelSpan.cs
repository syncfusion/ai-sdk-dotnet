

using Syncfusion.AI.Contract;
namespace Syncfusion.AI.Core;

/// <summary>
/// One step of a run, as shown in the trace panel.
/// </summary>
/// <param name="Kind">
/// The type of step.
/// </param>
/// <param name="State">
/// The outcome.
/// </param>
/// <param name="ToolName">
/// The tool name for a tool step, or <c>null</c>.
/// </param>
/// <param name="SourceRunId">
/// The run a delegated step came from, or <c>null</c>.
/// </param>
/// <param name="TokenCounts">
/// Token usage for a model step, or <c>null</c>.
/// </param>
/// <param name="EstimatedCostUsd">
/// Estimated cost in US dollars as text, or <c>null</c>.
/// </param>
/// <seealso cref="TracePanelTabs"/>
/// <seealso cref="TracePanelViewModel"/>
public sealed record TracePanelSpan(
    RunSpanKind Kind,
    RunSpanState State,
    string? ToolName,
    string? SourceRunId,
    ModelTokenCounts? TokenCounts,
    string? EstimatedCostUsd = null);
