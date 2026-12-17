namespace Syncfusion.AI.Core;

/// <summary>
/// What a run does when a tool handler throws.
/// </summary>
/// <seealso cref="SfRunner"/>
public enum ToolErrorPolicy
{
    /// <summary>
    /// Gives the model the redacted error message as a failed tool result and goes on. This is the
    /// default for a run.
    /// </summary>
    /// <seealso cref="ToolErrorPolicy"/>
    /// <seealso cref="SfRunner"/>
    FeedBack,

    /// <summary>
    /// Fails the run with <c>tool.handler_failed</c>. This is the default for a tool action.
    /// </summary>
    /// <seealso cref="ToolErrorPolicy"/>
    /// <seealso cref="SfRunner"/>
    Fail,
}
