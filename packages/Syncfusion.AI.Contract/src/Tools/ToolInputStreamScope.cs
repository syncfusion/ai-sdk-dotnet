namespace Syncfusion.AI.Contract;

/// <summary>
/// Lets a model function report the arguments of a tool call while the model is still streaming
/// them. The Core runner (<c>SfRunner</c>)
/// opens a scope around each model call when step events are on, and turns what the model function
/// reports into
/// <c>tool.input.start</c>, <c>tool.input.delta</c> and <c>tool.input.end</c> events as they
/// happen.
/// </summary>
/// <remarks>
/// A model function that cannot stream does nothing, and no tool-input events are emitted for its
/// calls.
/// The provider stream readers of <c>Syncfusion.AI.Providers</c> report OpenAI-style fragments,
/// Anthropic <c>input_json_delta</c> and Bedrock <c>toolUse</c> input.
/// </remarks>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
///
/// var log = new List&lt;string&gt;();
/// using (ToolInputStreamScope.Enter(
///     (id, name) =&gt; log.Add($"start {name}"),
///     (id, delta) =&gt; log.Add($"delta {delta}"),
///     id =&gt; log.Add("end")))
/// {
///     ToolInputStreamScope.EmitStart("call-1", "get_capital");
///     ToolInputStreamScope.EmitDelta("call-1", "{\"country\":");
///     ToolInputStreamScope.EmitEnd("call-1");
/// }
/// Console.WriteLine(string.Join("; ", log)); // start get_capital; delta {"country":; end
/// </code>
/// </example>
/// <seealso cref="ToolResultSerializer"/>
public static class ToolInputStreamScope
{
    private sealed record Sink(Action<string, string> OnStart, Action<string, string> OnDelta, Action<string> OnEnd);

    private static readonly AsyncLocal<Sink?> Current = new();

    /// <summary>
    /// Gets whether a runner is listening for tool-input events from the current model call.
    /// </summary>
    /// <seealso cref="ToolInputStreamScope"/>
    public static bool IsActive => Current.Value is not null;

    /// <summary>
    /// Opens a scope that receives the tool-input events reported until it is disposed. Used by the
    /// runner.
    /// </summary>
    /// <param name="onStart">
    /// Called with the call id and the tool name when the arguments start.
    /// </param>
    /// <param name="onDelta">
    /// Called with the call id and each piece of the argument text.
    /// </param>
    /// <param name="onEnd">
    /// Called with the call id when the arguments are complete.
    /// </param>
    /// <returns>
    /// A scope that restores the previous listener when disposed.
    /// </returns>
    /// <seealso cref="ToolInputStreamScope"/>
    public static IDisposable Enter(Action<string, string> onStart, Action<string, string> onDelta, Action<string> onEnd)
    {
        ArgumentNullException.ThrowIfNull(onStart);
        ArgumentNullException.ThrowIfNull(onDelta);
        ArgumentNullException.ThrowIfNull(onEnd);
        var previous = Current.Value;
        Current.Value = new Sink(onStart, onDelta, onEnd);
        return new Restore(previous);
    }

    /// <summary>
    /// Reports that the arguments of a tool call started. Does nothing when no runner is listening.
    /// </summary>
    /// <param name="id">
    /// The id of the tool call.
    /// </param>
    /// <param name="toolName">
    /// The name of the tool.
    /// </param>
    /// <seealso cref="ToolInputStreamScope"/>
    public static void EmitStart(string id, string toolName) => Current.Value?.OnStart(id, toolName);

    /// <summary>
    /// Reports a piece of the arguments of a tool call. Does nothing when no runner is listening.
    /// </summary>
    /// <param name="id">
    /// The id of the tool call.
    /// </param>
    /// <param name="delta">
    /// The piece of the argument text.
    /// </param>
    /// <seealso cref="ToolInputStreamScope"/>
    public static void EmitDelta(string id, string delta)
    {
        if (!string.IsNullOrEmpty(delta)) Current.Value?.OnDelta(id, delta);
    }

    /// <summary>
    /// Reports that the arguments of a tool call are complete. Does nothing when no runner is
    /// listening.
    /// </summary>
    /// <param name="id">
    /// The id of the tool call.
    /// </param>
    /// <seealso cref="ToolInputStreamScope"/>
    public static void EmitEnd(string id) => Current.Value?.OnEnd(id);

    private sealed class Restore(Sink? previous) : IDisposable
    {
        public void Dispose() => Current.Value = previous;
    }
}
