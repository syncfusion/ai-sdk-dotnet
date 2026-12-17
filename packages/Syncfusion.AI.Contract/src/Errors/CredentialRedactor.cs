// Coded SDK errors. Every code is listed in contract/schema/error-codes.json;
// a test fails when source throws a code that is missing there.
using System.Text.RegularExpressions;

namespace Syncfusion.AI.Contract;

/// <summary>
/// Removes credentials from text before it is put in an error message or a trace.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
///
/// var message = "Request failed with key sk-test-123456789";
/// Console.WriteLine(CredentialRedactor.Redact(message, ["sk-test-123456789"]));
/// // Request failed with key [REDACTED:SECRET]
/// </code>
/// </example>
/// <seealso cref="TenantIdentityContext"/>
public static class CredentialRedactor
{
    private const string Replacement = "[REDACTED:SECRET]";

    private static readonly Regex[] KeyPatterns =
    [
        new(@"\bsk-[A-Za-z0-9_-]{16,}\b", RegexOptions.CultureInvariant),
        new(@"\b(?:sk|pk|rk)[-_](?:live|test|proj|ant)[-_][A-Za-z0-9_-]{12,}\b", RegexOptions.CultureInvariant),
        new(@"\bBearer\s+[A-Za-z0-9._~+/=-]{12,}", RegexOptions.CultureInvariant),
        new(@"\bAIza[0-9A-Za-z_-]{30,}\b", RegexOptions.CultureInvariant),
        new(@"\bgh[pousr]_[A-Za-z0-9]{20,}\b", RegexOptions.CultureInvariant),
        new(@"\bgithub_pat_[A-Za-z0-9_]{20,}\b", RegexOptions.CultureInvariant),
        new(@"\b(?:AKIA|ASIA)[0-9A-Z]{16}\b", RegexOptions.CultureInvariant),
        new(@"\bxox[abprs]-[A-Za-z0-9-]{10,}", RegexOptions.CultureInvariant),
    ];

    /// <summary>
    /// Removes the given credential values and anything shaped like a provider key from text, such
    /// as a provider's
    /// error body that echoes the key it was sent.
    /// </summary>
    /// <param name="text">
    /// The text to clean.
    /// </param>
    /// <param name="credentials">
    /// Values to remove, such as the configured API key. Values shorter than 8 characters are
    /// ignored. Defaults to <c>null</c>.
    /// </param>
    /// <returns>
    /// The text with each credential replaced by <c>[REDACTED:SECRET]</c>.
    /// </returns>
    /// <seealso cref="CredentialRedactor"/>
    public static string Redact(string text, IEnumerable<string?>? credentials = null)
    {
        var result = text;
        foreach (var value in credentials ?? [])
        {
            if (value is { Length: >= 8 })
                result = result.Replace(value, Replacement, StringComparison.Ordinal);
        }
        foreach (var pattern in KeyPatterns)
            result = pattern.Replace(result, Replacement);
        return result;
    }
}
