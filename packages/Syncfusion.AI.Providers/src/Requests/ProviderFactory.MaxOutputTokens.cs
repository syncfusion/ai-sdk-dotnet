using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

internal sealed partial class ProviderFactory
{
    private static readonly System.Threading.AsyncLocal<int?> CurrentMaxOutputTokensValue = new();

    /// <summary>
    /// Gets the most output tokens the current model call may use, or <c>null</c> for no cap.
    /// Custom model callbacks can read it.
    /// </summary>
    internal static int? CurrentMaxOutputTokens => CurrentMaxOutputTokensValue.Value;

    /// <summary>
    /// Caps the output tokens of model calls made inside the returned scope. The built-in OpenAI,
    /// Azure and Anthropic callbacks send the cap.
    /// </summary>
    /// <param name="maxOutputTokens">
    /// The cap, or <c>null</c> for none.
    /// </param>
    /// <returns>
    /// A scope to dispose when the call is done.
    /// </returns>
    internal static IDisposable UseMaxOutputTokens(int? maxOutputTokens)
    {
        var previous = CurrentMaxOutputTokensValue.Value;
        CurrentMaxOutputTokensValue.Value = maxOutputTokens;
        return new MaxOutputTokensScope(previous);
    }

    /// <summary>
    /// The length cap of the model call in progress: the smaller of the scoped cap and the run's
    /// <c>MaxOutputTokens</c> (RG-02 D3).
    /// </summary>
    private static int? EffectiveMaxOutputTokens()
    {
        var scoped = CurrentMaxOutputTokensValue.Value;
        var run = ModelCallScopes.CallSettings?.MaxOutputTokens;
        return scoped is { } a && run is { } b ? Math.Min(a, b) : scoped ?? run;
    }

    private sealed class MaxOutputTokensScope(int? previous) : IDisposable
    {
        public void Dispose() => CurrentMaxOutputTokensValue.Value = previous;
    }
}
