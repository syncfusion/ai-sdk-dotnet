using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Syncfusion.AI.Contract;


namespace Syncfusion.AI.Core;

/// <summary>
/// Formats duration, cost and budget text for an agent view and cleans markdown for text to speech.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Core;
/// using System.Text.Json.Nodes;
///
/// Console.WriteLine(AssistViewFormatting.FormatDuration(450)); // 450ms
/// Console.WriteLine(AssistViewFormatting.FormatDuration(2500)); // 2.5s
/// Console.WriteLine(AssistViewFormatting.GetBudgetWarningState(0.9, 1.0)); // warning
/// </code>
/// </example>
/// <seealso cref="A2UiParsedClientMessage"/>
public static class AssistViewFormatting
{
    /// <summary>
    /// Formats a duration for display, such as <c>850ms</c>, <c>3.2s</c> or <c>2m 5s</c>.
    /// </summary>
    /// <param name="durationMs">
    /// The duration in milliseconds.
    /// </param>
    /// <returns>
    /// The text.
    /// </returns>
    /// <seealso cref="AssistViewFormatting"/>
    public static string FormatDuration(long durationMs)
    {
        if (durationMs < 1000) return $"{durationMs}ms";
        var seconds = durationMs / 1000.0;
        if (seconds < 60) return $"{seconds.ToString("0.0", CultureInfo.InvariantCulture)}s";
        var mins = (int)(seconds / 60);
        var remSec = (int)Math.Round(seconds % 60);
        return $"{mins}m {remSec}s";
    }

    /// <summary>
    /// Calculates the cost of a call.
    /// </summary>
    /// <param name="promptTokens">
    /// Tokens in the prompt.
    /// </param>
    /// <param name="completionTokens">
    /// Tokens in the response.
    /// </param>
    /// <param name="inputPricePerMillion">
    /// The price per million input tokens.
    /// </param>
    /// <param name="outputPricePerMillion">
    /// The price per million output tokens.
    /// </param>
    /// <returns>
    /// The cost, rounded to six decimal places.
    /// </returns>
    /// <seealso cref="AssistViewFormatting"/>
    public static double CalculateCost(int promptTokens, int completionTokens, double inputPricePerMillion, double outputPricePerMillion) =>
        Math.Round(((promptTokens * inputPricePerMillion) + (completionTokens * outputPricePerMillion)) / 1_000_000.0, 6);

    /// <summary>
    /// Gets the budget warning level.
    /// </summary>
    /// <param name="totalCost">
    /// The cost so far.
    /// </param>
    /// <param name="budget">
    /// The budget. A budget of 0 or less means no limit.
    /// </param>
    /// <returns>
    /// <c>exceeded</c> at or above the budget, <c>warning</c> at 80 percent or more, otherwise
    /// <c>none</c>.
    /// </returns>
    /// <seealso cref="AssistViewFormatting"/>
    public static string GetBudgetWarningState(double totalCost, double budget)
    {
        if (budget <= 0) return "none";
        var ratio = totalCost / budget;
        if (ratio >= 1.0) return "exceeded";
        if (ratio >= 0.8) return "warning";
        return "none";
    }
}
