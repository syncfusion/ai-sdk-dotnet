using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers
{
    /// <summary>
    /// What one call to an embedding model returned.
    /// </summary>
    /// <param name="Embeddings">
    /// One vector for each value, in order.
    /// </param>
    /// <param name="Tokens">
    /// The tokens the provider counted, or <c>null</c> when it did not report them. Defaults to
    /// <c>null</c>.
    /// </param>
    /// <param name="Warnings">
    /// Codes for settings the provider could not honor, or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <param name="Headers">
    /// The response headers without credentials (see
    /// <c>ModelResponseMetadata.FilterHeaders</c>), or <c>null</c>. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="EmbeddingModel"/>
    public sealed record EmbeddingCallResult(
        IReadOnlyList<float[]> Embeddings,
        int? Tokens = null,
        IReadOnlyList<string>? Warnings = null,
        IReadOnlyDictionary<string, string>? Headers = null);
}
