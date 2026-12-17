using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Settings of <see cref="SfMcpServer"/>.
/// </summary>
/// <seealso cref="SfMcpServer"/>
public sealed record SfMcpServerOptions
{
    /// <summary>
    /// Gets the tools the gateway offers, each with its handler.
    /// </summary>
    /// <seealso cref="SfMcpServerOptions"/>
    public required IEnumerable<(ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler)> Tools { get; init; }

    /// <summary>
    /// Gets the check of which tools the caller may see and run, and who may approve. Without it
    /// the gateway refuses every call that needs approval.
    /// </summary>
    /// <seealso cref="SfMcpServerOptions"/>
    public IToolAuthorizationEnforcer? Authorization { get; init; }

    /// <summary>
    /// Gets the check of tool output for unsafe content, or <c>null</c> for no check.
    /// </summary>
    /// <seealso cref="SfMcpServerOptions"/>
    public IGuardrailPipeline? Guardrails { get; init; }

    /// <summary>
    /// Gets the receiver of compliance audit records, or <c>null</c> for no audit log.
    /// </summary>
    /// <seealso cref="SfMcpServerOptions"/>
    public IComplianceAuditSink? AuditSink { get; init; }

    /// <summary>
    /// Gets how strictly the tenant is checked. The default is
    /// <see cref="TenantIsolationMode.Enforced"/>.
    /// </summary>
    /// <seealso cref="SfMcpServerOptions"/>
    public TenantIsolationMode MultiTenantMode { get; init; } = TenantIsolationMode.Enforced;

    /// <summary>
    /// Gets the clock for timestamps, or <c>null</c> for the system clock.
    /// </summary>
    /// <seealso cref="SfMcpServerOptions"/>
    public TimeProvider? TimeProvider { get; init; }

    /// <summary>
    /// Gets the creator of identifiers, or <c>null</c> for random GUIDs.
    /// </summary>
    /// <seealso cref="SfMcpServerOptions"/>
    public Func<string>? NewId { get; init; }

    /// <summary>
    /// Gets the store of facts about entities, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfMcpServerOptions"/>
    public IMemoryEntityFactStore? EntityGraph { get; init; }

    /// <summary>
    /// Gets the UI definitions that tools can show, by URI, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfMcpServerOptions"/>
    public IReadOnlyDictionary<string, string>? UiSurfaces { get; init; }

    /// <summary>
    /// Gets the OAuth scopes a caller must have, or <c>null</c>.
    /// </summary>
    /// <seealso cref="SfMcpServerOptions"/>
    public IReadOnlySet<string>? RequiredOAuthScopes { get; init; }

    /// <summary>
    /// Gets the path the gateway serves. The default is <c>/mcp</c>.
    /// </summary>
    /// <seealso cref="SfMcpServerOptions"/>
    public string EndpointPath { get; init; } = "/mcp";
}
