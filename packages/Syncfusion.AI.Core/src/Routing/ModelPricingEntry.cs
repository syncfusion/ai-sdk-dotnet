using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// The price of a model, used to estimate cost.
/// </summary>
/// <param name="ModelId">
/// Model identifier.
/// </param>
/// <param name="InputUsdPerMillionTokens">
/// US dollars per million input tokens.
/// </param>
/// <param name="OutputUsdPerMillionTokens">
/// US dollars per million output tokens.
/// </param>
/// <seealso cref="RouteCostEstimator"/>
public sealed record ModelPricingEntry(
    string ModelId,
    decimal InputUsdPerMillionTokens,
    decimal OutputUsdPerMillionTokens);
