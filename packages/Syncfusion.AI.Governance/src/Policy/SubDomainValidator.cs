using System.Text.RegularExpressions;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Checks the sub-domain that a customer picks, for example for a hosted site.
/// </summary>
internal static class SubDomainValidator
{
    private static readonly Regex Rfc1123LabelRegex = new(@"^[a-z0-9](?:[a-z0-9-]{1,61}[a-z0-9])?$", RegexOptions.Compiled);

    /// <summary>
    /// The names that cannot be used because the platform keeps them.
    /// </summary>
    public static readonly IReadOnlySet<string> ReservedSubDomains = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "api", "auth", "login", "localhost", "internal",
        "support", "system", "root", "www", "mail", "status",
    };

    /// <summary>
    /// Checks a sub-domain.
    /// </summary>
    /// <param name="subDomain">
    /// The sub-domain, or <c>null</c>.
    /// </param>
    /// <returns>
    /// Whether it is valid, and an error code when it is not.
    /// </returns>
    public static (bool IsValid, string? ErrorCode) Validate(string? subDomain)
    {
        if (string.IsNullOrWhiteSpace(subDomain))
            return (false, "EMPTY_SUBDOMAIN");
        var normalized = subDomain.Trim();
        if (ReservedSubDomains.Contains(normalized))
            return (false, "RESERVED_SUBDOMAIN");
        if (!Rfc1123LabelRegex.IsMatch(normalized))
            return (false, "INVALID_RFC1123_LABEL");
        return (true, null);
    }
}
