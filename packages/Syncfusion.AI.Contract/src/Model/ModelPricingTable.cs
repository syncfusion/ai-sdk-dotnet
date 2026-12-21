namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// The price of a model, used to estimate run cost.
    /// </summary>
    /// <seealso cref="ModelTokenCounts"/>
    /// <exception cref="AIException">
    /// A price is negative (code <c>pricing.invalid</c>).
    /// </exception>
    public sealed record ModelPricingTable
    {
        /// <summary>
        /// Creates the price of a model.
        /// </summary>
        /// <param name="ModelId">
        /// Model identifier the prices apply to.
        /// </param>
        /// <param name="InputCostPerMillionTokensUsd">
        /// US dollars per million prompt tokens. Zero or more.
        /// </param>
        /// <param name="OutputCostPerMillionTokensUsd">
        /// US dollars per million response tokens. Zero or more.
        /// </param>
        /// <param name="CachedInputCostPerMillionTokensUsd">
        /// US dollars per million cached prompt tokens, or <c>null</c>. Zero or more. Defaults to
        /// <c>null</c>.
        /// </param>
        /// <seealso cref="JsonPatchOperation"/>
        public ModelPricingTable(
            string ModelId,
            decimal InputCostPerMillionTokensUsd,
            decimal OutputCostPerMillionTokensUsd,
            decimal? CachedInputCostPerMillionTokensUsd = null)
        {
            this.ModelId = ModelId;
            this.InputCostPerMillionTokensUsd = InputCostPerMillionTokensUsd;
            this.OutputCostPerMillionTokensUsd = OutputCostPerMillionTokensUsd;
            this.CachedInputCostPerMillionTokensUsd = CachedInputCostPerMillionTokensUsd;
        }

        /// <summary>
        /// Gets the model identifier the prices apply to.
        /// </summary>
        /// <seealso cref="ModelPricingTable"/>
        public string ModelId { get; init; }

        private readonly decimal _input;
        private readonly decimal _output;
        private readonly decimal? _cachedInput;

        /// <summary>
        /// Gets the US dollars per million prompt tokens.
        /// </summary>
        /// <exception cref="AIException">
        /// The price is negative (code <c>pricing.invalid</c>), also through <c>with</c> or an
        /// object initializer.
        /// </exception>
        /// <seealso cref="ModelPricingTable"/>
        public decimal InputCostPerMillionTokensUsd { get => _input; init => _input = ValidPrice(ModelId, "input", value); }

        /// <summary>
        /// Gets the US dollars per million response tokens.
        /// </summary>
        /// <exception cref="AIException">
        /// The price is negative (code <c>pricing.invalid</c>), also through <c>with</c> or an
        /// object initializer.
        /// </exception>
        /// <seealso cref="ModelPricingTable"/>
        public decimal OutputCostPerMillionTokensUsd { get => _output; init => _output = ValidPrice(ModelId, "output", value); }

        /// <summary>
        /// Gets the US dollars per million cached prompt tokens, or <c>null</c>.
        /// </summary>
        /// <exception cref="AIException">
        /// The price is negative (code <c>pricing.invalid</c>), also through <c>with</c> or an
        /// object initializer.
        /// </exception>
        /// <seealso cref="ModelPricingTable"/>
        public decimal? CachedInputCostPerMillionTokensUsd { get => _cachedInput; init => _cachedInput = value is { } cached ? ValidPrice(ModelId, "cached input", cached) : null; }

        /// <summary>
        /// Splits the price into its parts, as the positional record did before prices were
        /// validated.
        /// </summary>
        /// <param name="ModelId">
        /// Model identifier the prices apply to.
        /// </param>
        /// <param name="InputCostPerMillionTokensUsd">
        /// US dollars per million prompt tokens.
        /// </param>
        /// <param name="OutputCostPerMillionTokensUsd">
        /// US dollars per million response tokens.
        /// </param>
        /// <param name="CachedInputCostPerMillionTokensUsd">
        /// US dollars per million cached prompt tokens, or <c>null</c>.
        /// </param>
        /// <seealso cref="ModelPricingTable"/>
        public void Deconstruct(
            out string ModelId,
            out decimal InputCostPerMillionTokensUsd,
            out decimal OutputCostPerMillionTokensUsd,
            out decimal? CachedInputCostPerMillionTokensUsd)
        {
            ModelId = this.ModelId;
            InputCostPerMillionTokensUsd = this.InputCostPerMillionTokensUsd;
            OutputCostPerMillionTokensUsd = this.OutputCostPerMillionTokensUsd;
            CachedInputCostPerMillionTokensUsd = this.CachedInputCostPerMillionTokensUsd;
        }

        /// <summary>
        /// Estimates what a model call cost. Live telemetry and the saved-run export both use it,
        /// so they agree. Cached input tokens cost the cached
        /// price when the table has one; otherwise they cost the input price.
        /// </summary>
        /// <param name="tokens">The tokens, or <c>null</c>.</param>
        /// <returns>The cost in US dollars rounded to 8 decimals, or <c>null</c> when the tokens
        /// are unknown.</returns>
        /// <seealso cref="ModelPricingTable"/>
        public decimal? EstimateCostUsd(ModelTokenCounts? tokens)
        {
            if (tokens is null) return null;
            var cached = CachedInputCostPerMillionTokensUsd is null ? 0 : Math.Min(tokens.Input, tokens.CachedInput ?? 0);
            var inputCost = ((tokens.Input - cached) / 1_000_000m) * InputCostPerMillionTokensUsd
                + (cached / 1_000_000m) * (CachedInputCostPerMillionTokensUsd ?? 0m);
            var outputCost = (tokens.Output / 1_000_000m) * OutputCostPerMillionTokensUsd;
            return decimal.Round(inputCost + outputCost, 8, MidpointRounding.AwayFromZero);
        }

        private static decimal ValidPrice(string modelId, string direction, decimal price) =>
            price >= 0m
                ? price
                : throw new AIException(
                    $"Price of the {direction} tokens of model '{modelId}' must be zero or more, got {price}.",
                    AIErrorCodes.PricingInvalid);
    }
}
