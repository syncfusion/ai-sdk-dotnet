namespace Syncfusion.AI.Core;

/// <summary>
/// Who is looking at the trace panel, which decides how much is shown.
/// </summary>
/// <seealso cref="TracePanel"/>
public enum TracePanelViewerKind
{
    /// <summary>
    /// A developer who may see the full trace.
    /// </summary>
    /// <seealso cref="TracePanelViewerKind"/>
    PrivilegedDeveloper,
    /// <summary>
    /// An end user who sees a trace only if the run was marked as redacted.
    /// </summary>
    /// <seealso cref="TracePanelViewerKind"/>
    RedactedEndUser,
}
