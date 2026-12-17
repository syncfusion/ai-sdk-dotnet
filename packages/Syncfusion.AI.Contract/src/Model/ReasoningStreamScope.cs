namespace Syncfusion.AI.Contract;

/// <summary>
/// Lets a model function report its reasoning while the model is still answering. The Core
/// runner (<c>SfRunner</c>) opens a scope
/// around each model call when <c>reasoningEvents</c> is on, and turns what the model function
/// reports into
/// <c>reasoning.start</c>, <c>reasoning.delta</c> and <c>reasoning.end</c> events as they happen.
/// </summary>
/// <remarks>
/// A model function that cannot stream does nothing: the runner then sends the turn's
/// <see cref="ModelTurn.Reasoning"/> as one block
/// when the call returns. <c>ChatClientTurnAdapter</c> reports reasoning from a streaming
/// <c>IChatClient</c>.
/// </remarks>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
///
/// var received = new List&lt;string&gt;();
/// using (ReasoningStreamScope.Enter(received.Add, () =&gt; received.Add("&lt;end&gt;")))
/// {
///     ReasoningStreamScope.EmitDelta("Thinking about Italy... ");
///     ReasoningStreamScope.End();
/// }
/// Console.WriteLine(string.Join("", received)); // Thinking about Italy... &lt;end&gt;
/// </code>
/// </example>
/// <seealso cref="RunEvent"/>
public static class ReasoningStreamScope
{
    private sealed record Sink(Action<string> OnDelta, Action OnEnd);

    private static readonly AsyncLocal<Sink?> Current = new();

    /// <summary>
    /// Gets whether a runner is listening for reasoning from the current model call.
    /// </summary>
    /// <seealso cref="ReasoningStreamScope"/>
    public static bool IsActive => Current.Value is not null;

    /// <summary>
    /// Opens a scope that receives the reasoning reported until it is disposed. Used by the runner.
    /// </summary>
    /// <param name="onDelta">
    /// Called with each piece of reasoning text.
    /// </param>
    /// <param name="onEnd">
    /// Called when the model stops reasoning, for example when its answer begins.
    /// </param>
    /// <returns>
    /// A scope that restores the previous listener when disposed.
    /// </returns>
    /// <seealso cref="ReasoningStreamScope"/>
    public static IDisposable Enter(Action<string> onDelta, Action onEnd)
    {
        ArgumentNullException.ThrowIfNull(onDelta);
        ArgumentNullException.ThrowIfNull(onEnd);
        var previous = Current.Value;
        Current.Value = new Sink(onDelta, onEnd);
        return new Restore(previous);
    }

    /// <summary>
    /// Reports a piece of reasoning text. Does nothing when no runner is listening.
    /// </summary>
    /// <param name="text">
    /// The reasoning text.
    /// </param>
    /// <seealso cref="ReasoningStreamScope"/>
    public static void EmitDelta(string text)
    {
        if (!string.IsNullOrEmpty(text)) Current.Value?.OnDelta(text);
    }

    /// <summary>
    /// Reports that the current block of reasoning is over. Reasoning that follows opens a new
    /// block.
    /// </summary>
    /// <seealso cref="ReasoningStreamScope"/>
    public static void End() => Current.Value?.OnEnd();

    private sealed class Restore(Sink? previous) : IDisposable
    {
        public void Dispose() => Current.Value = previous;
    }
}
