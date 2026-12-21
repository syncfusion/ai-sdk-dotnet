using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Estimates token counts and cost for model calls.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Core;
///
/// var pricing = new ModelPricingEntry("demo-model", 1.00m, 2.00m);
///
/// var tokens = RouteCostEstimator.EstimateTokens("What is the capital of Italy?");
/// var reserved = RouteCostEstimator.EstimateReservedCostUsd(pricing, tokens, maxTokens: 100);
/// var actual = RouteCostEstimator.CalculateActualCostUsd(pricing, 1_000_000, 500_000);
/// Console.WriteLine(tokens &gt; 0); // True
/// Console.WriteLine(reserved &gt; 0); // True
/// Console.WriteLine(actual); // 2.000
/// </code>
/// </example>
/// <seealso cref="ModelPricingEntry"/>
public static class RouteCostEstimator
{
    /// <summary>
    /// The output tokens assumed when a call has no maximum: 1,024.
    /// </summary>
    /// <seealso cref="RouteCostEstimator"/>
    public const int DefaultOutputReserveTokens = 1024;

    /// <summary>
    /// Estimates the tokens in a text as one token per four characters, rounded up.
    /// </summary>
    /// <param name="text">
    /// The text, or <c>null</c>.
    /// </param>
    /// <returns>
    /// 0 for an empty text; otherwise at least 1.
    /// </returns>
    /// <seealso cref="RouteCostEstimator"/>
    public static int EstimateTokens(string? text) =>
        string.IsNullOrEmpty(text) ? 0 : Math.Max(1, ContextEngine.EstimateTokens(text));

    /// <summary>
    /// Estimates the cost to reserve before a call, assuming the response uses its maximum length.
    /// </summary>
    /// <param name="pricing">
    /// The model's prices.
    /// </param>
    /// <param name="promptTokens">
    /// Tokens in the prompt. Negative values count as 0.
    /// </param>
    /// <param name="maxTokens">
    /// The response limit, or <c>null</c> to assume <see cref="DefaultOutputReserveTokens"/>.
    /// </param>
    /// <returns>
    /// The cost in US dollars, rounded to eight decimal places.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="pricing"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="RouteCostEstimator"/>
    /// <seealso cref="ModelPricingEntry"/>
    public static decimal EstimateReservedCostUsd(
        ModelPricingEntry pricing,
        int promptTokens,
        int? maxTokens = null)
    {
        ArgumentNullException.ThrowIfNull(pricing);
        var reservedOutput = maxTokens is > 0 ? maxTokens.Value : DefaultOutputReserveTokens;
        var inputCost = (Math.Max(0, promptTokens) / 1_000_000m) * pricing.InputUsdPerMillionTokens;
        var outputCost = (reservedOutput / 1_000_000m) * pricing.OutputUsdPerMillionTokens;
        return Math.Round(inputCost + outputCost, 8);
    }

    /// <summary>
    /// Calculates the real cost after a call finished.
    /// </summary>
    /// <param name="pricing">
    /// The model's prices.
    /// </param>
    /// <param name="promptTokens">
    /// Tokens in the prompt.
    /// </param>
    /// <param name="completionTokens">
    /// Tokens in the response.
    /// </param>
    /// <returns>
    /// The cost in US dollars, rounded to eight decimal places.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="pricing"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="RouteCostEstimator"/>
    /// <seealso cref="ModelPricingEntry"/>
    public static decimal CalculateActualCostUsd(
        ModelPricingEntry pricing,
        int promptTokens,
        int completionTokens)
    {
        ArgumentNullException.ThrowIfNull(pricing);
        var inputCost = (Math.Max(0, promptTokens) / 1_000_000m) * pricing.InputUsdPerMillionTokens;
        var outputCost = (Math.Max(0, completionTokens) / 1_000_000m) * pricing.OutputUsdPerMillionTokens;
        return Math.Round(inputCost + outputCost, 8);
    }
}
