namespace Syncfusion.AI.Core;

/// <summary>
/// Everything the trace panel needs to show one run.
/// </summary>
/// <param name="RunId">
/// The run identifier.
/// </param>
/// <param name="Spans">
/// The steps of the run.
/// </param>
/// <param name="Tabs">
/// The content of each tab, or <c>null</c>.
/// </param>
/// <param name="PlatformSkin">
/// The UI platform the view was built for, or <c>null</c>.
/// </param>
/// <param name="FailureVisibility">
/// The first failure, or <c>null</c> if nothing failed.
/// </param>
/// <seealso cref="TracePanelSpan"/>
/// <seealso cref="TracePanelTabs"/>
/// <seealso cref="TracePanelFailureVisibility"/>
public sealed record TracePanelViewModel(
    string RunId,
    IReadOnlyList<TracePanelSpan> Spans,
    TracePanelTabs? Tabs = null,
    string? PlatformSkin = null,
    TracePanelFailureVisibility? FailureVisibility = null);
