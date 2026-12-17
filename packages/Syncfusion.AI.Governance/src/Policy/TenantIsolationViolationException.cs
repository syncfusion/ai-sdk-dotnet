namespace Syncfusion.AI.Governance;

/// <summary>
/// Thrown when a missing or cross-tenant access is attempted under TenantIsolationMode.Enforced.
/// </summary>
/// <param name="message">
/// What was attempted.
/// </param>
/// <seealso cref="TenantIsolationGuard"/>
public sealed class TenantIsolationViolationException(string message) : InvalidOperationException(message);
