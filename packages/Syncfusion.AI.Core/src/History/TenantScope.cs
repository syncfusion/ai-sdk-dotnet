using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Core;

/// <summary>
/// Limits a data operation to one tenant and user.
/// </summary>
/// <param name="TenantId">
/// Tenant identifier.
/// </param>
/// <param name="UserId">
/// User identifier.
/// </param>
/// <param name="AppId">
/// Application identifier, or <c>null</c>. Defaults to <c>null</c>.
/// </param>
/// <seealso cref="IThreadStore"/>
internal sealed record TenantScope(
    string TenantId,
    string UserId,
    string? AppId = null);
