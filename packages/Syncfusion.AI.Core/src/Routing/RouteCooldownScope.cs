namespace Syncfusion.AI.Core;

/// <summary>
/// Whose requests a provider's rate-limit cooldown applies to.
/// </summary>
/// <seealso cref="RouteInProcessEngine"/>
public enum RouteCooldownScope
{
    /// <summary>
    /// A cooldown set by one tenant's rate limit applies to that tenant only, when the request has
    /// a tenant id. A request without one stays global.
    /// </summary>
    /// <seealso cref="RouteCooldownScope"/>
    Tenant,

    /// <summary>
    /// A cooldown applies to every tenant.
    /// </summary>
    /// <seealso cref="RouteCooldownScope"/>
    Global,
}
