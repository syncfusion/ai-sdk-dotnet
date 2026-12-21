

using Syncfusion.AI.Contract;
namespace Syncfusion.AI.Core;

/// <summary>
/// The tabs of the trace panel.
/// </summary>
/// <param name="TimelineAndSpans">
/// The timeline of steps.
/// </param>
/// <param name="ContextDebug">
/// The report of what went into the prompt, or <c>null</c>.
/// </param>
/// <param name="Routing">
/// The routing choices.
/// </param>
/// <seealso cref="TracePanelSpan"/>
/// <seealso cref="TracePanelRouting"/>
/// <seealso cref="TracePanelViewModel"/>
public sealed record TracePanelTabs(
    IReadOnlyList<TracePanelSpan> TimelineAndSpans,
    ContextReport? ContextDebug,
    IReadOnlyList<TracePanelRouting> Routing);
