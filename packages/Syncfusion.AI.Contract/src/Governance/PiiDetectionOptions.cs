namespace Syncfusion.AI.Contract;

/// <summary>
/// Options for <see cref="PiiDetectors.Detect"/> and <see cref="PiiDetectors.Redact"/>.
/// </summary>
/// <example>
/// <code>
/// var kinds = PiiDetectors.Detect(serialized, new PiiDetectionOptions { ShouldDetectEntropy =
/// false });
/// </code>
/// </example>
/// <seealso cref="PiiDetectors"/>
public sealed class PiiDetectionOptions
{
    /// <summary>
    /// Whether the high-entropy token check runs. Set it to <c>false</c> for structured text, such
    /// as
    /// a serialized record whose ids look random. Defaults to <c>true</c>.
    /// </summary>
    /// <seealso cref="PiiDetectionOptions"/>
    public bool ShouldDetectEntropy { get; init; } = true;
}
