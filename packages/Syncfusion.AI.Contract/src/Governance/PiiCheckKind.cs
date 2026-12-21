namespace Syncfusion.AI.Contract;

/// <summary>
/// A check a match must pass to count.
/// </summary>
/// <seealso cref="PiiDetector"/>
/// <seealso cref="PiiDetectors"/>
public enum PiiCheckKind
{
    /// <summary>
    /// No check.
    /// </summary>
    /// <seealso cref="PiiCheckKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    None,
    /// <summary>
    /// The Luhn check of a card number.
    /// </summary>
    /// <seealso cref="PiiCheckKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    Luhn,
    /// <summary>
    /// The mod-97 check of an IBAN.
    /// </summary>
    /// <seealso cref="PiiCheckKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    Iban,
    /// <summary>
    /// The area, group and serial rules of a social security number.
    /// </summary>
    /// <seealso cref="PiiCheckKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    Ssn,
}
