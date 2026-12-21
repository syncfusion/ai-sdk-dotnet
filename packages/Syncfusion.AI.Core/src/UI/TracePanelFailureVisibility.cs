

using Syncfusion.AI.Contract;
namespace Syncfusion.AI.Core;

/// <summary>
/// The first failing step of a run, for a failure banner.
/// </summary>
/// <param name="FailingSpanKind">
/// The kind of the failing step, or <c>null</c>.
/// </param>
/// <param name="FailingToolName">
/// The tool of the failing step, or <c>null</c>.
/// </param>
/// <param name="FailureReason">
/// Why the run failed, or <c>null</c>.
/// </param>
/// <seealso cref="TracePanelViewModel"/>
public sealed record TracePanelFailureVisibility(
    RunSpanKind? FailingSpanKind,
    string? FailingToolName,
    RunFailureKind? FailureReason);
