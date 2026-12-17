namespace Syncfusion.AI.Governance;

/// <summary>
/// A piece of text that was recognized as personal data.
/// </summary>
/// <param name="Start">
/// The position of the first character.
/// </param>
/// <param name="End">
/// The position after the last character.
/// </param>
/// <param name="EntityType">
/// The kind of data, such as <c>PERSON</c> or <c>EMAIL_ADDRESS</c>.
/// </param>
/// <param name="Score">
/// How sure the detector is, from 0 to 1.
/// </param>
/// <param name="RawValue">
/// The text itself. Treat it as sensitive.
/// </param>
/// <seealso cref="PresidioAnonymizationResult"/>
/// <seealso cref="PresidioAnonymizer"/>
/// <seealso cref="GuardrailStreamScanner"/>
public sealed record PresidioEntitySpan(
    int Start,
    int End,
    string EntityType,
    double Score,
    string RawValue);
