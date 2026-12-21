namespace Syncfusion.AI.Governance;

/// <summary>
/// Enforces hard tenant partitioning for cache scopes, thread lookups, and document/resource
/// access.
/// </summary>
/// <example>
/// <code>
/// using Syncfusion.AI.Contract;
/// using Syncfusion.AI.Governance;
///
/// Console.WriteLine(TenantIsolationGuard.RequireTenantId("tenant-a")); // tenant-a
/// try
/// {
///     TenantIsolationGuard.EnsureSameTenant("tenant-a", "tenant-b");
/// }
/// catch (TenantIsolationViolationException e)
/// {
///     Console.WriteLine(e.Message);
/// }
/// </code>
/// </example>
/// <seealso cref="SfMcpServer"/>
public static class TenantIsolationGuard
{
    /// <summary>
    /// Gets the tenant, and refuses a missing one when tenants are enforced.
    /// </summary>
    /// <param name="tenantId">
    /// The tenant, or <c>null</c>.
    /// </param>
    /// <param name="mode">
    /// How strict the check is. The default is <see cref="TenantIsolationMode.Enforced"/>.
    /// </param>
    /// <returns>
    /// The tenant.
    /// </returns>
    /// <exception cref="TenantIsolationViolationException">
    /// The tenant is missing and tenants are enforced.
    /// </exception>
    /// <seealso cref="TenantIsolationGuard"/>
    /// <seealso cref="TenantIsolationMode"/>
    public static string RequireTenantId(string? tenantId, TenantIsolationMode mode = TenantIsolationMode.Enforced)
    {
        if (mode == TenantIsolationMode.Enforced && string.IsNullOrWhiteSpace(tenantId))
            throw new TenantIsolationViolationException("TenantId is required when TenantIsolationMode is Enforced.");
        return tenantId ?? "";
    }

    /// <summary>
    /// Checks that two tenants are the same.
    /// </summary>
    /// <param name="expectedTenantId">
    /// The tenant that is expected.
    /// </param>
    /// <param name="actualTenantId">
    /// The tenant that was found.
    /// </param>
    /// <param name="mode">
    /// How strict the check is. The default is <see cref="TenantIsolationMode.Enforced"/>.
    /// </param>
    /// <exception cref="TenantIsolationViolationException">
    /// The tenants differ and tenants are enforced.
    /// </exception>
    /// <seealso cref="TenantIsolationGuard"/>
    /// <seealso cref="TenantIsolationMode"/>
    public static void EnsureSameTenant(string? expectedTenantId, string? actualTenantId, TenantIsolationMode mode = TenantIsolationMode.Enforced)
    {
        if (mode == TenantIsolationMode.Enforced)
        {
            var expected = RequireTenantId(expectedTenantId, mode);
            var actual = RequireTenantId(actualTenantId, mode);
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
                throw new TenantIsolationViolationException($"Cross-tenant access denied between '{expected}' and '{actual}'.");
        }
        else if (!string.IsNullOrWhiteSpace(expectedTenantId) && !string.IsNullOrWhiteSpace(actualTenantId)
                 && !string.Equals(expectedTenantId, actualTenantId, StringComparison.Ordinal))
        {
            throw new TenantIsolationViolationException($"Cross-tenant access denied between '{expectedTenantId}' and '{actualTenantId}'.");
        }
    }

}
