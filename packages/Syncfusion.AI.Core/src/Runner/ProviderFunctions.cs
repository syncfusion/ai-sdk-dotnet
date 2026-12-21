using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Turns a provider into the model functions the runner loop calls.
/// </summary>
internal static class ProviderFunctions
{
    /// <summary>The model function of a provider.</summary>
    public static Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, Task<ModelTurn>> CompleteOf(IAIProvider provider) =>
        provider is DelegateProvider delegateProvider ? delegateProvider.Complete : provider.CompleteAsync;

    /// <summary>
    /// The streaming function of a provider, or <c>null</c> when it does not stream. A
    /// <see cref="DelegateProvider"/> without a <c>Stream</c> function does not stream.
    /// </summary>
    public static Func<IReadOnlyList<RunMessage>, IReadOnlyList<ToolDeclaration>, CancellationToken, IAsyncEnumerable<ModelChunk>>? StreamOf(IAIProvider provider) =>
        provider switch
        {
            DelegateProvider { Stream: { } stream } => stream,
            DelegateProvider => null,
            IStreamingAIProvider streaming => streaming.StreamAsync,
            _ => null,
        };
}
