using System.Text;
using System.Text.Json.Serialization;

namespace Syncfusion.AI.Contract
{
    /// <summary>
    /// Identifies who is making a request: tenant, user, roles and claims.
    /// </summary>
    /// <remarks>
    /// Authorization checks, audit records and guardrails all use this context. It is passed to
    /// tools through
    /// <see cref="TenantIdentityScope"/>.
    /// <para>
    /// <c>DelegatedAccessToken</c> is never written by <c>ToString</c> and
    /// is never serialized by System.Text.Json.
    /// </para>
    /// </remarks>
    /// <param name="TenantId">
    /// Tenant identifier.
    /// </param>
    /// <param name="UserId">
    /// User identifier.
    /// </param>
    /// <param name="Roles">
    /// Roles the user holds.
    /// </param>
    /// <param name="Claims">
    /// Additional identity claims.
    /// </param>
    /// <param name="DelegatedAccessToken">
    /// A token for calling downstream services as the user, or <c>null</c>. Treat as a secret.
    /// It is never logged or serialized: <c>ToString</c> omits it and JSON
    /// serialization skips it. Defaults to <c>null</c>.
    /// </param>
    /// <seealso cref="IToolAuthorizationEnforcer"/>
    /// <seealso cref="TenantIdentityScope"/>
    /// <seealso cref="IGuardrailPipeline"/>
    public sealed record TenantIdentityContext(
        string TenantId,
        string UserId,
        IReadOnlySet<string> Roles,
        IReadOnlyDictionary<string, string> Claims,
        [property: JsonIgnore] string? DelegatedAccessToken = null)
    {
        private bool PrintMembers(StringBuilder builder)
        {
            builder.Append("TenantId = ").Append(TenantId);
            builder.Append(", UserId = ").Append(UserId);
            builder.Append(", Roles = ").Append(Roles);
            builder.Append(", Claims = ").Append(Claims);
            return true;
        }
    }
}
