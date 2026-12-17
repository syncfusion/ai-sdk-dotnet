using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Settings for <see cref="SfTraceServer"/>.
/// </summary>
/// <seealso cref="SfTraceServer"/>
public sealed class SfTraceServerOptions
{
    /// <summary>
    /// Removes sensitive data from a run before it is shown, or <c>null</c> to use the built-in
    /// rules.
    /// </summary>
    /// <seealso cref="SfTraceServerOptions"/>
    public Func<RunRecord, RunRecord>? Redactor { get; init; }

    /// <summary>
    /// Whether runs are redacted before they are shown. Defaults to <c>true</c>.
    /// </summary>
    /// <seealso cref="SfTraceServerOptions"/>
    public bool ShouldEnforceRedaction { get; init; } = true;
}
