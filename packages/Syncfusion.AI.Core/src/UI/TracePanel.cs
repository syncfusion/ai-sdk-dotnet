

using Syncfusion.AI.Contract;
namespace Syncfusion.AI.Core;

/// <summary>
/// Builds the data for a trace panel from a run record.
/// </summary>
/// <remarks>
/// The panel is off by default. When it is on, a developer sees every run. An end user sees a run
/// only when the record
/// carries the attribute <c>sf.ai.trace_redacted</c> set to <c>true</c>, which means the record was
/// redacted for display.
/// </remarks>
/// <example>
/// <code>
/// TracePanelViewModel? view = TracePanel.Build(run, TracePanelState.Enabled);
/// if (view is not null)
///     foreach (var span in view.Spans) Console.WriteLine($"{span.Kind}: {span.State}");
/// </code>
/// </example>
/// <seealso cref="TracePanelViewModel"/>
public static class TracePanel
{
    /// <summary>
    /// The supported UI platforms: React, Blazor, Angular, Vue, MAUI, WinUI, WPF and WinForms.
    /// Names are compared without regard to case.
    /// </summary>
    /// <seealso cref="TracePanel"/>
    public static readonly IReadOnlySet<string> SupportedPlatformSkins = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "React",
        "Blazor",
        "Angular",
        "Vue",
        "MAUI",
        "WinUI",
        "WPF",
        "WinForms",
    };

    /// <summary>
    /// Builds the trace view for Blazor.
    /// </summary>
    /// <param name="run">
    /// The run, or <c>null</c>.
    /// </param>
    /// <param name="state">
    /// <see cref="TracePanelState.Enabled"/> to build a view. The default is
    /// <see cref="TracePanelState.Disabled"/>.
    /// </param>
    /// <param name="viewerRole">
    /// The viewer: <c>PrivilegedDeveloper</c> or <c>RedactedEndUser</c>. Defaults to
    /// <c>PrivilegedDeveloper</c>.
    /// </param>
    /// <returns>
    /// The view, or <c>null</c> when the panel is off, there is no run, or the viewer may not see
    /// the run.
    /// </returns>
    /// <seealso cref="TracePanel"/>
    /// <seealso cref="TracePanelViewModel"/>
    /// <seealso cref="TracePanelState"/>
    public static TracePanelViewModel? Build(RunRecord? run, TracePanelState state = TracePanelState.Disabled, string viewerRole = "PrivilegedDeveloper") =>
        BuildForPlatform(run, "Blazor", state, viewerRole) is { } view
            ? view with { PlatformSkin = null }
            : null;

    /// <summary>
    /// Builds the trace view for a UI platform.
    /// </summary>
    /// <param name="run">
    /// The run, or <c>null</c>.
    /// </param>
    /// <param name="platformSkin">
    /// The platform. See <see cref="SupportedPlatformSkins"/>.
    /// </param>
    /// <param name="state">
    /// <see cref="TracePanelState.Enabled"/> to build a view. The default is
    /// <see cref="TracePanelState.Disabled"/>.
    /// </param>
    /// <param name="viewerRole">
    /// The viewer: <c>PrivilegedDeveloper</c> or <c>RedactedEndUser</c>. Defaults to
    /// <c>PrivilegedDeveloper</c>.
    /// </param>
    /// <returns>
    /// The view, or <c>null</c> when the panel is off, there is no run, or the viewer may not see
    /// the run.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="platformSkin"/> is not a supported platform.
    /// </exception>
    /// <seealso cref="TracePanel"/>
    /// <seealso cref="TracePanelViewModel"/>
    public static TracePanelViewModel? BuildForPlatform(
        RunRecord? run,
        string platformSkin,
        TracePanelState state = TracePanelState.Disabled,
        string viewerRole = "PrivilegedDeveloper")
    {
        if (string.IsNullOrWhiteSpace(platformSkin) || !SupportedPlatformSkins.Contains(platformSkin))
            throw new ArgumentException($"Unsupported Trace Panel platform skin '{platformSkin}'.", nameof(platformSkin));
        if (state != TracePanelState.Enabled || run is null) return null;
        if (string.Equals(viewerRole, "RedactedEndUser", StringComparison.OrdinalIgnoreCase)
            && (run.Attributes is null || !run.Attributes.TryGetValue("sf.ai.trace_redacted", out var redacted) || redacted != "true"))
            return null;

        var spans = run.Spans.Select(span =>
        {
            string? cost = null;
            if (span.Attributes is not null && span.Attributes.TryGetValue("sf.ai.cost.estimated_usd", out var c))
                cost = c;
            return new TracePanelSpan(span.Kind, span.State, span.ToolName, span.SourceRunId, span.TokenCounts, cost);
        }).ToList();

        var routing = run.Spans
            .Where(span => span.Kind == RunSpanKind.Router || (span.Kind == RunSpanKind.Model && span.Provider is not null))
            .Select(span => new TracePanelRouting(span.Provider, span.ModelId, span.Attributes))
            .ToList();
        var tabs = new TracePanelTabs(spans, run.ContextReport, routing);

        TracePanelFailureVisibility? failureVisibility = null;
        var failingSpan = run.Spans.FirstOrDefault(s => s.State == RunSpanState.Error);
        if (run.Status == RunStatus.Failed || failingSpan is not null)
        {
            failureVisibility = new TracePanelFailureVisibility(
                failingSpan?.Kind,
                failingSpan?.ToolName,
                run.FailureReason);
        }

        return new TracePanelViewModel(run.Id, spans, tabs, platformSkin, failureVisibility);
    }
}
