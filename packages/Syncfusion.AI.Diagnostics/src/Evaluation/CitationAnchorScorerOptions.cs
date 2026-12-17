namespace Syncfusion.AI.Diagnostics;

/// <summary>
/// Settings for <see cref="CitationAnchorScorer"/>.
/// </summary>
/// <seealso cref="CitationAnchorScorer"/>
public sealed class CitationAnchorScorerOptions
{
    /// <summary>
    /// Whether a citation that has no anchor fails. Defaults to <c>true</c>.
    /// </summary>
    /// <seealso cref="CitationAnchorScorerOptions"/>
    /// <seealso cref="CitationAnchorScorer"/>
    public bool IsAnchorRequired { get; init; } = true;
}
