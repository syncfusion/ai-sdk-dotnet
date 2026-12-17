namespace Syncfusion.AI.Contract;

/// <summary>
/// The kinds of private data and secrets the shared detector finds.
/// </summary>
/// <seealso cref="PiiDetector"/>
/// <seealso cref="PiiDetectors"/>
public enum PiiKind
{
    /// <summary>
    /// An email address.
    /// </summary>
    /// <seealso cref="PiiKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    Email,
    /// <summary>
    /// A phone number.
    /// </summary>
    /// <seealso cref="PiiKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    Phone,
    /// <summary>
    /// A payment card number that passes the Luhn check.
    /// </summary>
    /// <seealso cref="PiiKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    Card,
    /// <summary>
    /// An IBAN that passes the mod-97 check.
    /// </summary>
    /// <seealso cref="PiiKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    Iban,
    /// <summary>
    /// A US social security number.
    /// </summary>
    /// <seealso cref="PiiKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    Ssn,
    /// <summary>
    /// A MAC address.
    /// </summary>
    /// <seealso cref="PiiKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    Mac,
    /// <summary>
    /// An API key, token, private key or password assignment.
    /// </summary>
    /// <seealso cref="PiiKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    ApiKey,
    /// <summary>
    /// A long token that looks random.
    /// </summary>
    /// <seealso cref="PiiKind"/>
    /// <seealso cref="PiiDetector"/>
    /// <seealso cref="PiiDetectors"/>
    EntropySecret,
}
