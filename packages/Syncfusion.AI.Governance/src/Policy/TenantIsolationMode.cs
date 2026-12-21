namespace Syncfusion.AI.Governance;

/// <summary>
/// Multi-tenant isolation enforcement mode.
/// </summary>
/// <seealso cref="TenantIsolationGuard"/>
/// <seealso cref="SfMcpServer"/>
public enum TenantIsolationMode
{
    /// <summary>
    /// A missing tenant is allowed.
    /// </summary>
    /// <seealso cref="TenantIsolationMode"/>
    /// <seealso cref="TenantIsolationGuard"/>
    /// <seealso cref="SfMcpServer"/>
    Optional,
    /// <summary>
    /// A missing or different tenant is an error. This is the default.
    /// </summary>
    /// <seealso cref="TenantIsolationMode"/>
    /// <seealso cref="TenantIsolationGuard"/>
    /// <seealso cref="SfMcpServer"/>
    Enforced,
}
