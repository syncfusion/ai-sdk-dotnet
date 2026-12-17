using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Providers;

/// <summary>
/// Embeds texts with retries and batching, and compares vectors.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Providers;
///
/// // A stand-in for an embedding service: one 2-number vector per text.
/// var model = new EmbeddingModel(
///     "demo", "demo-embed", maxEmbeddingsPerCall: 10,
///     (values, headers, ct) =&gt; Task.FromResult(new EmbeddingCallResult(
///         values.Select(v =&gt; new float[] { v.Length, 1 }).ToList())));
///
/// var one = await Embeddings.EmbedAsync(model, "hello");
/// var many = await Embeddings.EmbedManyAsync(model, ["hello", "world!"]);
/// Console.WriteLine(one.Embedding.Length); // 2
/// Console.WriteLine(many.Embeddings.Count); // 2
/// var similarity = Embeddings.CosineSimilarity(one.Embedding, one.Embedding);
/// Console.WriteLine(Math.Round(similarity, 3)); // 1
/// </code>
/// </example>
/// <seealso cref="EmbedManyResult"/>
public static class Embeddings
{
    private const int DefaultMaxRetries = 2;

    /// <summary>
    /// Turns one text into a vector, retrying a retryable failure.
    /// </summary>
    /// <param name="model">
    /// The embedding model, from <c>SfProviders.EmbeddingModel()</c>.
    /// </param>
    /// <param name="value">
    /// The text to embed.
    /// </param>
    /// <param name="maxRetries">
    /// How often a retryable failure is tried again. Defaults to 2.
    /// </param>
    /// <param name="headers">
    /// Extra request headers. The provider's own headers win. Defaults to <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Stops the call and the waits between retries.
    /// </param>
    /// <returns>
    /// The text, its vector, the usage and the warnings.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="maxRetries"/> is negative.
    /// </exception>
    /// <exception cref="AIException">
    /// The classified <c>provider.*</c> code when the call fails for good.
    /// </exception>
    /// <seealso cref="Embeddings"/>
    /// <seealso cref="EmbedResult"/>
    public static async Task<EmbedResult> EmbedAsync(
        EmbeddingModel model,
        string value,
        int maxRetries = DefaultMaxRetries,
        IReadOnlyDictionary<string, string>? headers = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        CheckMaxRetries(maxRetries);
        var result = await CallWithRetryAsync(model, [value], maxRetries, headers, cancellationToken).ConfigureAwait(false);
        return new EmbedResult(value, result.Embeddings.Count > 0 ? result.Embeddings[0] : [], new EmbeddingUsage(result.Tokens ?? 0), result.Warnings ?? []);
    }

    /// <summary>
    /// Turns many texts into vectors. Texts beyond the model's
    /// <c>EmbeddingModel.MaxEmbeddingsPerCall</c> go in several batches,
    /// which run up to <paramref name="maxParallelCalls"/> at once; the vectors come back in the
    /// order of the texts.
    /// </summary>
    /// <param name="model">
    /// The embedding model, from <c>SfProviders.EmbeddingModel()</c>.
    /// </param>
    /// <param name="values">
    /// The texts to embed.
    /// </param>
    /// <param name="maxParallelCalls">
    /// The most batches in flight at once. <c>null</c> means all of them.
    /// </param>
    /// <param name="maxRetries">
    /// How often a retryable failure of one batch is tried again. Defaults to 2.
    /// </param>
    /// <param name="headers">
    /// Extra request headers. The provider's own headers win. Defaults to <c>null</c>.
    /// </param>
    /// <param name="cancellationToken">
    /// Stops the calls and the waits between retries.
    /// </param>
    /// <returns>
    /// The texts, their vectors, the summed usage, the warnings and one response for each batch.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="maxRetries"/> is negative, or <paramref name="maxParallelCalls"/> is less
    /// than 1.
    /// </exception>
    /// <exception cref="AIException">
    /// The classified <c>provider.*</c> code when a batch fails for good; the other batches'
    /// results are dropped.
    /// </exception>
    /// <seealso cref="Embeddings"/>
    /// <seealso cref="EmbedManyResult"/>
    public static async Task<EmbedManyResult> EmbedManyAsync(
        EmbeddingModel model,
        IReadOnlyList<string> values,
        int? maxParallelCalls = null,
        int maxRetries = DefaultMaxRetries,
        IReadOnlyDictionary<string, string>? headers = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(values);
        CheckMaxRetries(maxRetries);
        var size = model.MaxEmbeddingsPerCall ?? Math.Max(values.Count, 1);
        var batches = new List<IReadOnlyList<string>>();
        for (var start = 0; start < values.Count; start += size)
            batches.Add(values.Skip(start).Take(size).ToList());
        var parallel = maxParallelCalls ?? Math.Max(batches.Count, 1);
        if (parallel < 1) throw new ArgumentOutOfRangeException(nameof(maxParallelCalls), parallel, "maxParallelCalls must be 1 or more.");

        var results = new EmbeddingCallResult[batches.Count];
        using var gate = new SemaphoreSlim(parallel);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var tasks = batches.Select(async (batch, index) =>
        {
            await gate.WaitAsync(stop.Token).ConfigureAwait(false);
            try
            {
                results[index] = await CallWithRetryAsync(model, batch, maxRetries, headers, stop.Token).ConfigureAwait(false);
            }
            catch
            {
                await stop.CancelAsync().ConfigureAwait(false);
                throw;
            }
            finally { gate.Release(); }
        }).ToList();
        try
        {
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }
        catch
        {
            // Report the first real failure, not the cancellation it caused in the other batches.
            if (cancellationToken.IsCancellationRequested) throw;
            var failed = tasks.First(t => t.IsFaulted && t.Exception!.InnerException is not OperationCanceledException);
            throw failed.Exception!.InnerException!;
        }

        return new EmbedManyResult(
            values,
            results.SelectMany(r => r.Embeddings).ToList(),
            new EmbeddingUsage(results.Sum(r => r.Tokens ?? 0)),
            results.SelectMany(r => r.Warnings ?? []).ToList(),
            results.Select(r => r.Headers is null ? null : new EmbeddingResponse(r.Headers)).ToList());
    }

    /// <summary>
    /// Measures how alike two vectors point, from <c>-1</c> (opposite) to <c>1</c> (the same
    /// direction).
    /// </summary>
    /// <param name="a">
    /// The first vector.
    /// </param>
    /// <param name="b">
    /// The second vector.
    /// </param>
    /// <returns>
    /// The cosine of the angle between them, or <c>0</c> when either vector has zero length.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The vectors differ in length.
    /// </exception>
    /// <seealso cref="Embeddings"/>
    public static double CosineSimilarity(IReadOnlyList<float> a, IReadOnlyList<float> b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.Count != b.Count)
            throw new ArgumentException($"Vectors must have the same length (a: {a.Count}, b: {b.Count}).");
        double dot = 0, normA = 0, normB = 0;
        for (var i = 0; i < a.Count; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }
        return normA == 0 || normB == 0 ? 0.0 : dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
    }

    private static void CheckMaxRetries(int maxRetries)
    {
        if (maxRetries < 0) throw new ArgumentOutOfRangeException(nameof(maxRetries), maxRetries, "maxRetries must be 0 or more.");
    }

    private static async Task<EmbeddingCallResult> CallWithRetryAsync(
        EmbeddingModel model, IReadOnlyList<string> values, int maxRetries, IReadOnlyDictionary<string, string>? headers, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            AIException error;
            try
            {
                return await model.DoEmbedAsync(values, headers, ct).ConfigureAwait(false);
            }
            catch (AIException ex) { error = ex; }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                throw new AIException(ex.Message, AIErrorCodes.ProviderCallFailed, ex);
            }
            if (ct.IsCancellationRequested || !error.IsRetryable || attempt >= maxRetries) throw error;
            var delay = DelayFor(model.Retry, attempt, error);
            if (model.Sleep is { } sleep) await sleep(delay, ct).ConfigureAwait(false);
            else await Task.Delay(delay, ct).ConfigureAwait(false);
        }
    }

    private static TimeSpan DelayFor(EmbeddingRetryOptions retry, int attempt, AIException error)
    {
        if (error.RetryAfterSeconds is { } seconds) return TimeSpan.FromMilliseconds(Math.Min(retry.MaxDelayMs, seconds * 1000.0));
        var ceiling = Math.Min((double)retry.MaxDelayMs, retry.InitialDelayMs * Math.Pow(2, attempt));
        return TimeSpan.FromMilliseconds(retry.Jitter == EmbeddingJitter.Full ? Math.Floor(Random.Shared.NextDouble() * ceiling) : ceiling);
    }
}
