namespace Syncfusion.AI.Providers;

/// <summary>
/// What <see cref="Embeddings.EmbedManyAsync"/> returns.
/// </summary>
/// <param name="Values">
/// The texts that were embedded.
/// </param>
/// <param name="Embeddings">
/// One vector for each text, in the order of <paramref name="Values"/>.
/// </param>
/// <param name="Usage">
/// The tokens of all batches, summed; a batch that reports none counts <c>0</c>.
/// </param>
/// <param name="Warnings">
/// The warnings of all batches.
/// </param>
/// <param name="Responses">
/// The response of each batch, in order; <c>null</c> for a batch whose provider sent no headers.
/// </param>
/// <seealso cref="Embeddings"/>
public sealed record EmbedManyResult(
    IReadOnlyList<string> Values,
    IReadOnlyList<float[]> Embeddings,
    EmbeddingUsage Usage,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<EmbeddingResponse?> Responses);
