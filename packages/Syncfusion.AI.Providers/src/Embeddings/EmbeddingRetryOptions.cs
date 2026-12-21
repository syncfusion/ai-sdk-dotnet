namespace Syncfusion.AI.Providers
{
    /// <summary>
    /// How an embedding call waits between retries.
    /// </summary>
    /// <seealso cref="EmbeddingModel"/>
    public sealed record EmbeddingRetryOptions
    {
        /// <summary>
        /// Gets the first delay in milliseconds. Defaults to 500.
        /// </summary>
        /// <seealso cref="EmbeddingRetryOptions"/>
        public int InitialDelayMs { get; init; } = 500;

        /// <summary>
        /// Gets the longest delay in milliseconds. Defaults to 20000.
        /// </summary>
        /// <seealso cref="EmbeddingRetryOptions"/>
        public int MaxDelayMs { get; init; } = 20000;

        /// <summary>
        /// Gets how the delay is randomized. Defaults to <see cref="EmbeddingJitter.Full"/>.
        /// </summary>
        /// <seealso cref="EmbeddingRetryOptions"/>
        /// <seealso cref="EmbeddingJitter"/>
        public EmbeddingJitter Jitter { get; init; } = EmbeddingJitter.Full;
    }

    /// <summary>
    /// How an embedding retry randomizes its delay.
    /// </summary>
    /// <seealso cref="EmbeddingRetryOptions"/>
    public enum EmbeddingJitter
    {
        /// <summary>
        /// Waits a random time up to the delay.
        /// </summary>
        /// <seealso cref="EmbeddingJitter"/>
        Full,

        /// <summary>
        /// Waits the delay.
        /// </summary>
        /// <seealso cref="EmbeddingJitter"/>
        None,
    }
}
