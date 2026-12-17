using System.Text.Json.Nodes;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Per-call model settings shared by the runner, a run and a model call.
    /// </summary>
    /// <seealso cref="ToolChoice"/>
    /// <seealso cref="ReasoningSettings"/>
    /// <seealso cref="ModelCallScopes"/>
    public sealed record ModelCallSettings
    {
        /// <summary>
        /// Sampling temperature, or <c>null</c>. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public double? Temperature { get; init; }

        /// <summary>
        /// The most tokens the model may write, or <c>null</c>. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public int? MaxOutputTokens { get; init; }

        /// <summary>
        /// Which tool the model must call, or <c>null</c> for auto. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public ToolChoice? ToolChoice { get; init; }

        /// <summary>
        /// Reasoning settings, or <c>null</c>. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public ReasoningSettings? Reasoning { get; init; }

        /// <summary>
        /// Settings only one provider understands, keyed by provider kind, or <c>null</c>. Never
        /// recorded. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public IReadOnlyDictionary<string, JsonObject>? ProviderOptions { get; init; }

        /// <summary>
        /// Nucleus sampling, 0 to 1, or <c>null</c>. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public double? TopP { get; init; }

        /// <summary>
        /// Sample from the top K tokens (at least 1), or <c>null</c>. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public int? TopK { get; init; }

        /// <summary>
        /// A seed for repeatable sampling, or <c>null</c>. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public int? Seed { get; init; }

        /// <summary>
        /// Sequences that end the answer, or <c>null</c>. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public IReadOnlyList<string>? StopSequences { get; init; }

        /// <summary>
        /// Penalty for tokens already used, -2 to 2, or <c>null</c>. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public double? PresencePenalty { get; init; }

        /// <summary>
        /// Penalty by how often a token was used, -2 to 2, or <c>null</c>. Defaults to
        /// <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public double? FrequencyPenalty { get; init; }

        /// <summary>
        /// Extra HTTP headers for the call. The provider's own auth headers win. Values are never
        /// recorded. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public IReadOnlyDictionary<string, string>? Headers { get; init; }

        /// <summary>
        /// Retries after the first attempt (0 makes one attempt), or <c>null</c> to use the
        /// runner's retry options. Defaults to <c>null</c>.
        /// </summary>
        /// <seealso cref="ModelCallSettings"/>
        public int? MaxRetries { get; init; }
    }
}
