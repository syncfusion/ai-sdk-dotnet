namespace Syncfusion.AI.Providers;

/// <summary>
/// What <see cref="Embeddings.EmbedAsync"/> returns.
/// </summary>
/// <param name="Value">
/// The text that was embedded.
/// </param>
/// <param name="Embedding">
/// Its vector.
/// </param>
/// <param name="Usage">
/// The tokens the provider counted; <c>0</c> when it did not report them.
/// </param>
/// <param name="Warnings">
/// Codes for settings the provider could not honor.
/// </param>
/// <seealso cref="Embeddings"/>
public sealed record EmbedResult(string Value, float[] Embedding, EmbeddingUsage Usage, IReadOnlyList<string> Warnings);

/// <summary>
/// The tokens an embedding call used.
/// </summary>
/// <param name="Tokens">
/// The tokens the provider counted; <c>0</c> when it did not report them.
/// </param>
/// <seealso cref="EmbedResult"/>
public sealed record EmbeddingUsage(int Tokens);

/// <summary>
/// The response details of one embedding batch.
/// </summary>
/// <param name="Headers">
/// The response headers without credentials.
/// </param>
/// <seealso cref="EmbedManyResult"/>
public sealed record EmbeddingResponse(IReadOnlyDictionary<string, string> Headers);
