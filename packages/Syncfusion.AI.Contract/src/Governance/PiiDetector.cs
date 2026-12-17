namespace Syncfusion.AI.Contract;

/// <summary>
/// One detector: a pattern, written as data, and the check a match must pass.
/// </summary>
/// <param name="Type">
/// The kind of data it finds.
/// </param>
/// <param name="Source">
/// The regular expression.
/// </param>
/// <param name="IsCaseInsensitive">
/// Whether the pattern ignores case. Defaults to <c>false</c>.
/// </param>
/// <param name="Check">
/// The check a match must pass. Defaults to <c>PiiCheckKind.None</c>.
/// </param>
/// <seealso cref="PiiKind"/>
/// <seealso cref="PiiCheckKind"/>
/// <seealso cref="PiiDetectors"/>
public sealed record PiiDetector(PiiKind Type, string Source, bool IsCaseInsensitive = false, PiiCheckKind Check = PiiCheckKind.None);
