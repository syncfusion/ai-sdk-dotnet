using System.Text.Json;
using Syncfusion.AI.Contract;

namespace Syncfusion.AI.Governance;

/// <summary>
/// Host MCP server gateway exposing ExposeViaMcp tools, IMemoryEntityFactStore resources, and ui://
/// surfaces through the Layer 5 7-gate pipeline.
/// </summary>
/// <remarks>
/// A tool call that needs approval is refused with <c>approval_not_configured</c> when no
/// <c>IToolAuthorizationEnforcer</c> is set, whatever the caller passes (D-090).
/// </remarks>
/// <seealso cref="SfMcpServerOptions"/>
/// <seealso cref="TenantIsolationMode"/>
public sealed class SfMcpServer
{
    private readonly Dictionary<string, (ToolDeclaration Declaration, Func<string, CancellationToken, Task<string>> Handler)> _tools;
    private readonly TimeProvider _timeProvider;
    private readonly Func<string> _newId;
    private readonly IToolAuthorizationEnforcer? authorization;
    private readonly IGuardrailPipeline? guardrails;
    private readonly IComplianceAuditSink? auditSink;
    private readonly TenantIsolationMode multiTenantMode;
    private readonly IMemoryEntityFactStore? entityGraph;
    private readonly IReadOnlyDictionary<string, string>? uiSurfaces;
    private readonly IReadOnlySet<string>? requiredOAuthScopes;

    private SfMcpServer(SfMcpServerOptions settings)
    {
        _tools = settings.Tools.ToDictionary(t => t.Declaration.Name, StringComparer.Ordinal);
        _timeProvider = settings.TimeProvider ?? TimeProvider.System;
        _newId = settings.NewId ?? (() => Guid.NewGuid().ToString());
        authorization = settings.Authorization;
        guardrails = settings.Guardrails;
        auditSink = settings.AuditSink;
        multiTenantMode = settings.MultiTenantMode;
        entityGraph = settings.EntityGraph;
        uiSurfaces = settings.UiSurfaces;
        requiredOAuthScopes = settings.RequiredOAuthScopes;
        EndpointPath = settings.EndpointPath;
    }

    /// <summary>
    /// Gets the path where the gateway is mapped.
    /// </summary>
    /// <seealso cref="SfMcpServer"/>
    public string EndpointPath { get; }

    /// <summary>
    /// Creates an MCP gateway for a set of tools, with authorization, guardrails and audit.
    /// </summary>
    /// <param name="settings">
    /// The tools and the checks around them.
    /// </param>
    /// <returns>
    /// The gateway.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="settings"/> is <c>null</c>.
    /// </exception>
    /// <seealso cref="SfMcpServer"/>
    /// <seealso cref="SfMcpServerOptions"/>
    public static SfMcpServer Create(SfMcpServerOptions settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new SfMcpServer(settings);
    }

    /// <summary>
    /// Checks that the user has the required OAuth scopes.
    /// </summary>
    /// <param name="identity">
    /// The user.
    /// </param>
    /// <returns>
    /// <c>true</c> if the user has them, or if none are required.
    /// </returns>
    /// <seealso cref="SfMcpServer"/>
    public bool ValidateOAuthScopes(TenantIdentityContext identity)
    {
        if (requiredOAuthScopes is null || requiredOAuthScopes.Count == 0)
            return true;
        var raw = identity.Claims.GetValueOrDefault("scope") ?? identity.Claims.GetValueOrDefault("scp") ?? "";
        var granted = raw.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);
        return requiredOAuthScopes.All(granted.Contains);
    }

    /// <summary>
    /// Lists the tools that the user may see.
    /// </summary>
    /// <param name="identity">
    /// The user.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The tools.
    /// </returns>
    /// <seealso cref="SfMcpServer"/>
    public async Task<IReadOnlyList<ToolDeclaration>> ListToolsAsync(TenantIdentityContext identity, CancellationToken ct = default)
    {
        TenantIsolationGuard.RequireTenantId(identity.TenantId, multiTenantMode);
        if (!ValidateOAuthScopes(identity))
            throw new UnauthorizedAccessException("Missing required OAuth 2.1 scope for MCP server access.");
        var mcpTools = _tools.Values
            .Select(t => t.Declaration)
            .Where(d => authorization is not SfToolAuthorization enforcer || enforcer.IsExposedViaMcp(d.Name))
            .ToList();
        return authorization is null
            ? mcpTools
            : await authorization.FilterVisibleToolsAsync(mcpTools, identity, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Runs a tool call after the checks.
    /// </summary>
    /// <param name="call">
    /// The call.
    /// </param>
    /// <param name="identity">
    /// The user.
    /// </param>
    /// <param name="approval">
    /// The answer of the person, or <c>null</c> if none was given yet. It counts only when an
    /// <c>IToolAuthorizationEnforcer</c> is set.
    /// </param>
    /// <param name="approverIdentity">
    /// The person who approved it, or <c>null</c>.
    /// </param>
    /// <param name="runId">
    /// The run, for the audit record, or <c>null</c>.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The tool message with the result. A refused call returns a failed message.
    /// </returns>
    /// <seealso cref="SfMcpServer"/>
    public async Task<RunMessage> InvokeToolAsync(
        ToolCall call,
        TenantIdentityContext identity,
        ApprovalDecision? approval = null,
        TenantIdentityContext? approverIdentity = null,
        string? runId = null,
        CancellationToken ct = default)
    {
        TenantIsolationGuard.RequireTenantId(identity.TenantId, multiTenantMode);
        var activeRunId = runId ?? _newId();
        if (!ValidateOAuthScopes(identity))
        {
            await EmitAuditAsync(activeRunId, identity, ComplianceAuditEventKinds.ToolAuthorizationDenied, new { call.Id, reason = "oauth_scope_missing" }, call.Name, approved: false, ct: ct).ConfigureAwait(false);
            return new RunMessage(RunMessageKind.Tool, "Missing required OAuth 2.1 scope for MCP tool invocation.", ToolCallId: call.Id, ToolName: call.Name, IsFailed: true);
        }
        var visible = await ListToolsAsync(identity, ct).ConfigureAwait(false);
        if (!visible.Any(d => string.Equals(d.Name, call.Name, StringComparison.Ordinal)) || !_tools.TryGetValue(call.Name, out var tool))
        {
            await EmitAuditAsync(activeRunId, identity, ComplianceAuditEventKinds.ToolAuthorizationDenied, new { call.Id, call.InputJson }, call.Name, approved: false, ct: ct).ConfigureAwait(false);
            return new RunMessage(RunMessageKind.Tool, $"Tool '{call.Name}' is not exposed or visible via MCP.", ToolCallId: call.Id, ToolName: call.Name, IsFailed: true);
        }

        var decision = authorization is null
            ? ToolAuthorizationDecisionKind.Approved
            : await authorization.EvaluatePolicyAsync(call, identity, ct).ConfigureAwait(false);
        if (decision == ToolAuthorizationDecisionKind.Denied)
        {
            await EmitAuditAsync(activeRunId, identity, ComplianceAuditEventKinds.ToolAuthorizationDenied, new { call.Id, call.InputJson }, call.Name, approved: false, ct: ct).ConfigureAwait(false);
            return new RunMessage(RunMessageKind.Tool, $"Tool '{call.Name}' is not authorized for the current identity.", ToolCallId: call.Id, ToolName: call.Name, IsFailed: true);
        }

        var approvalFailure = await RequireApprovalAsync(call, identity, IsApprovalRequired(call, tool.Declaration, decision), approval, approverIdentity, activeRunId, ct).ConfigureAwait(false);
        if (approvalFailure is not null)
            return approvalFailure;

        await EmitAuditAsync(activeRunId, identity, ComplianceAuditEventKinds.ToolAuthorized, new { call.Id, call.InputJson }, call.Name, approved: true, ct: ct).ConfigureAwait(false);
        string rawOutput;
        using (TenantIdentityScope.Enter(identity))
        {
            rawOutput = await tool.Handler(call.InputJson, ct).ConfigureAwait(false) ?? "";
        }
        var processed = rawOutput;
        if (guardrails is not null && processed.Length > 0)
        {
            var inspected = await guardrails.InspectUntrustedDataAsync($"mcp:{call.Name}", processed, ct).ConfigureAwait(false);
            processed = inspected.ProcessedContent;
            if (inspected.Findings.Count > 0)
                await EmitAuditAsync(activeRunId, identity, ComplianceAuditEventKinds.GuardrailTriggered, new { findings = inspected.Findings }, call.Name, ct: ct).ConfigureAwait(false);
            if (!inspected.IsAllowed)
                return new RunMessage(RunMessageKind.Tool, "policy_blocked", ToolCallId: call.Id, ToolName: call.Name, IsFailed: true);
        }
        await EmitAuditAsync(activeRunId, identity, ComplianceAuditEventKinds.ToolExecuted, new { call.Id, result = processed }, call.Name, ct: ct).ConfigureAwait(false);
        return new RunMessage(RunMessageKind.Tool, processed, ToolCallId: call.Id, ToolName: call.Name);
    }

    // An MCP call needs a person's approval unless the policy of the tool opts out.
    private bool IsApprovalRequired(ToolCall call, ToolDeclaration declaration, ToolAuthorizationDecisionKind decision) =>
        declaration.RequiresApproval
            || decision == ToolAuthorizationDecisionKind.RequiresUserApproval
            || authorization is not SfToolAuthorization skipCheck
            || !skipCheck.IsMcpApprovalSkipped(call.Name);

    // Returns the message that ends the call, or null when the call may run.
    private async Task<RunMessage?> RequireApprovalAsync(
        ToolCall call,
        TenantIdentityContext identity,
        bool isApprovalRequired,
        ApprovalDecision? approval,
        TenantIdentityContext? approverIdentity,
        string activeRunId,
        CancellationToken ct)
    {
        if (isApprovalRequired)
        {
            if (authorization is null)
            {
                // D-090: without an enforcer nobody can vouch for the approver, so the call never
                // runs.
                await EmitAuditAsync(activeRunId, identity, ComplianceAuditEventKinds.ApprovalRequested, new { call.Id, call.InputJson }, call.Name, ct: ct).ConfigureAwait(false);
                return new RunMessage(RunMessageKind.Tool, "approval_not_configured", ToolCallId: call.Id, ToolName: call.Name, IsFailed: true);
            }
            if (approval != ApprovalDecision.Approved)
            {
                await EmitAuditAsync(activeRunId, identity, ComplianceAuditEventKinds.ApprovalRequested, new { call.Id, call.InputJson }, call.Name, ct: ct).ConfigureAwait(false);
                return new RunMessage(RunMessageKind.Tool, "requires_user_approval", ToolCallId: call.Id, ToolName: call.Name, IsPartial: true);
            }
            var actor = approverIdentity ?? identity;
            if (!await authorization.AuthorizeApprovalAsync(call.Name, identity, actor, ct).ConfigureAwait(false))
            {
                await EmitAuditAsync(activeRunId, identity, ComplianceAuditEventKinds.ApprovalDecided, new { call.Id, approved = false }, call.Name, actor.UserId, false, ct).ConfigureAwait(false);
                return new RunMessage(RunMessageKind.Tool, $"Approver '{actor.UserId}' is not authorized to approve tool '{call.Name}'.", ToolCallId: call.Id, ToolName: call.Name, IsFailed: true);
            }
            await EmitAuditAsync(activeRunId, identity, ComplianceAuditEventKinds.ApprovalDecided, new { call.Id, approved = true }, call.Name, actor.UserId, true, ct).ConfigureAwait(false);
        }
        return null;
    }

    /// <summary>
    /// Handles a JSON-RPC message of the MCP protocol.
    /// </summary>
    /// <param name="jsonRpcRequest">
    /// The request.
    /// </param>
    /// <param name="identity">
    /// The user.
    /// </param>
    /// <param name="approval">
    /// The answer of the person, or <c>null</c> if none was given yet.
    /// </param>
    /// <param name="approverIdentity">
    /// The person who approved it, or <c>null</c>.
    /// </param>
    /// <param name="ct">
    /// Cancels the operation.
    /// </param>
    /// <returns>
    /// The response as JSON.
    /// </returns>
    /// <seealso cref="SfMcpServer"/>
    public async Task<string> HandleJsonRpcAsync(
        string jsonRpcRequest,
        TenantIdentityContext identity,
        ApprovalDecision? approval = null,
        TenantIdentityContext? approverIdentity = null,
        CancellationToken ct = default)
    {
        using var doc = JsonDocument.Parse(jsonRpcRequest);
        var root = doc.RootElement;
        var id = root.TryGetProperty("id", out var idEl) ? idEl.Clone() : JsonSerializer.SerializeToElement(1);
        var method = root.GetProperty("method").GetString() ?? "";

        if (!ValidateOAuthScopes(identity))
            return JsonSerializer.Serialize(new { jsonrpc = "2.0", id, error = new { code = -32001, message = "OAuth 2.1 scope validation failed." } }, JsonWireFormat.Options);

        switch (method)
        {
            case "tools/list":
                {
                    var visible = await ListToolsAsync(identity, ct).ConfigureAwait(false);
                    return JsonSerializer.Serialize(new { jsonrpc = "2.0", id, result = new { tools = visible } }, JsonWireFormat.Options);
                }
            case "tools/call":
                {
                    var @params = root.GetProperty("params");
                    var name = @params.GetProperty("name").GetString()!;
                    var argsJson = @params.TryGetProperty("arguments", out var argsEl) ? argsEl.GetRawText() : "{}";
                    var msg = await InvokeToolAsync(new ToolCall($"rpc-{id}", name, argsJson), identity, approval, approverIdentity, ct: ct).ConfigureAwait(false);
                    return JsonSerializer.Serialize(new
                    {
                        jsonrpc = "2.0",
                        id,
                        result = new { isError = msg.IsFailed == true, isPartial = msg.IsPartial == true, content = new[] { new { type = "text", text = msg.Text } } },
                    }, JsonWireFormat.Options);
                }
            case "resources/list":
                {
                    TenantIsolationGuard.RequireTenantId(identity.TenantId, multiTenantMode);
                    var resources = new List<object>();
                    if (uiSurfaces is not null)
                    {
                        foreach (var uri in uiSurfaces.Keys)
                            resources.Add(new { uri, mimeType = "application/vnd.syncfusion.a2ui+json" });
                    }
                    return JsonSerializer.Serialize(new { jsonrpc = "2.0", id, result = new { resources } }, JsonWireFormat.Options);
                }
            case "resources/read":
                return await ReadResourceAsync(root, id, identity, ct).ConfigureAwait(false);
            default:
                return JsonSerializer.Serialize(new { jsonrpc = "2.0", id, error = new { code = -32601, message = $"Method '{method}' not found." } }, JsonWireFormat.Options);
        }
    }

    private async Task<string> ReadResourceAsync(JsonElement root, JsonElement id, TenantIdentityContext identity, CancellationToken ct)
    {
        TenantIsolationGuard.RequireTenantId(identity.TenantId, multiTenantMode);
        var @params = root.GetProperty("params");
        var uri = @params.GetProperty("uri").GetString()!;
        if (uri.StartsWith("ui://", StringComparison.Ordinal) && uiSurfaces is not null && uiSurfaces.TryGetValue(uri, out var surfaceJson))
            return JsonSerializer.Serialize(new { jsonrpc = "2.0", id, result = new { contents = new[] { new { uri, text = surfaceJson } } } }, JsonWireFormat.Options);
        if (uri.StartsWith("entity://", StringComparison.Ordinal) && entityGraph is not null)
        {
            var entityId = uri["entity://".Length..];
            var facts = await entityGraph.GetActiveEntityFactsAsync(identity.TenantId, entityId, identity, ct).ConfigureAwait(false);
            return JsonSerializer.Serialize(new { jsonrpc = "2.0", id, result = new { contents = new[] { new { uri, facts } } } }, JsonWireFormat.Options);
        }
        return JsonSerializer.Serialize(new { jsonrpc = "2.0", id, error = new { code = -32002, message = $"Resource '{uri}' not found." } }, JsonWireFormat.Options);
    }

    private async Task EmitAuditAsync(
        string runId,
        TenantIdentityContext identity,
        string eventType,
        object payload,
        string? toolName = null,
        string? approvalActorId = null,
        bool? approved = null,
        CancellationToken ct = default)
    {
        if (auditSink is null) return;
        var record = new ComplianceAuditRecord(
            _newId(),
            _timeProvider.GetUtcNow(),
            identity.TenantId,
            identity.UserId,
            runId,
            eventType,
            null,
            toolName,
            approvalActorId,
            approved,
            JsonCanonicalizer.ComputeSha256(payload),
            "",
            "");
        await auditSink.WriteAuditRecordAsync(record, ct).ConfigureAwait(false);
    }
}
