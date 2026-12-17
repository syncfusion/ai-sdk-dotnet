namespace Syncfusion.AI.Contract;

/// <summary>
/// Reports progress from a streaming model callback so its caller can enforce an idle timeout.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
///
/// var count = 0;
/// using (StreamActivity.Enter(() =&gt; count++))
/// {
///     StreamActivity.Report();
///     StreamActivity.Report();
/// }
/// Console.WriteLine(count); // 2
/// </code>
/// </example>
/// <seealso cref="Enter(Action)"/>
public static class StreamActivity
{
    private static readonly AsyncLocal<Action?> Current = new();

    /// <summary>
    /// Registers a callback for progress reports in the current asynchronous flow. Dispose nested
    /// scopes in last-in, first-out order.
    /// </summary>
    /// <param name="onActivity">
    /// The callback to run on each report.
    /// </param>
    /// <returns>
    /// The scope that restores the previous callback when disposed.
    /// </returns>
    /// <seealso cref="Report"/>
    public static IDisposable Enter(Action onActivity)
    {
        var previous = Current.Value;
        Current.Value = onActivity;
        return new Restore(previous);
    }

    /// <summary>
    /// Invokes the current callback synchronously. Call this for progress such as a network read,
    /// including a read that yields no text. With no active callback, this method does nothing.
    /// An exception from the callback propagates to the caller.
    /// </summary>
    /// <seealso cref="Enter(Action)"/>
    public static void Report() => Current.Value?.Invoke();

    private sealed class Restore(Action? previous) : IDisposable
    {
        public void Dispose() => Current.Value = previous;
    }
}
