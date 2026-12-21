using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

internal static class FeedbackReasonNormalizer
{
    private static readonly HashSet<string> CanonicalSet = new(FeedbackReasonCodes.CanonicalChips, StringComparer.Ordinal);

    /// <summary>
    /// Maps partner reason IDs (such as <c>notFactual</c>, <c>didntFollow</c>, <c>wrongTool</c>,
    /// <c>tooLong</c>, <c>formatting</c>) and snake_case aliases to
    /// <see cref="FeedbackReasonCodes.CanonicalChips"/>.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> Aliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["notfactual"] = "Inaccurate",
            ["not_factual"] = "Inaccurate",
            ["hallucination"] = "Inaccurate",
            ["inaccurate"] = "Inaccurate",
            ["outdated"] = "Outdated source",
            ["outdatedsource"] = "Outdated source",
            ["outdated_source"] = "Outdated source",
            ["outdated_citation"] = "Outdated source",
            ["outdated source"] = "Outdated source",
            ["didntfollow"] = "Missing source",
            ["didnt_follow"] = "Missing source",
            ["missingsource"] = "Missing source",
            ["missing_source"] = "Missing source",
            ["missing source"] = "Missing source",
            ["wrongtool"] = "Wrong tool called",
            ["wrong_tool"] = "Wrong tool called",
            ["wrong_tool_call"] = "Wrong tool called",
            ["wrongtoolcalled"] = "Wrong tool called",
            ["wrong tool called"] = "Wrong tool called",
            ["toolong"] = "Formatting",
            ["too_long"] = "Formatting",
            ["formatting"] = "Formatting",
        };

    /// <summary>
    /// Normalizes a feedback reason chip or partner reason ID to one of
    /// <see cref="FeedbackReasonCodes.CanonicalChips"/>.
    /// </summary>
    /// <param name="reasonCode">
    /// The reason chip or partner reason ID, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The canonical reason chip, or <c>null</c> when empty.
    /// </returns>
    internal static string? Normalize(string? reasonCode)
    {
        if (string.IsNullOrWhiteSpace(reasonCode))
            return null;
        var trimmed = reasonCode.Trim();
        if (CanonicalSet.Contains(trimmed))
            return trimmed;
        return Aliases.TryGetValue(trimmed, out var mapped) ? mapped : trimmed;
    }
}
