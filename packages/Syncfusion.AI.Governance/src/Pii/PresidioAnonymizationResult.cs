namespace Syncfusion.AI.Governance;

/// <summary>
/// The result of removing personal data from a text.
/// </summary>
/// <param name="Text">
/// The text after the data was removed.
/// </param>
/// <param name="IsBlocked">
/// <c>true</c> if the text must not be used at all.
/// </param>
/// <param name="Entities">
/// The data that was found.
/// </param>
/// <seealso cref="PresidioEntitySpan"/>
/// <seealso cref="PresidioAnonymizer"/>
public sealed record PresidioAnonymizationResult(
    string Text,
    bool IsBlocked,
    IReadOnlyList<PresidioEntitySpan> Entities);
