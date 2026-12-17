# Syncfusion.AI.Governance

What an agent may see and do, for the Syncfusion® AI SDK for .NET: tool authorization by role, approval validation, guardrails and PII redaction, a tamper-evident audit log, tenant isolation, and SSRF checks. It runs inside your process; no policy service is called unless you plug one in.

## Install

```bash
dotnet add package Syncfusion.AI.Core
dotnet add package Syncfusion.AI.Providers
dotnet add package Syncfusion.AI.Governance
```

Requires .NET 8 or later.

## Quick start: role-gated tools

```csharp
using Syncfusion.AI.Contract;
using Syncfusion.AI.Core;
using Syncfusion.AI.Governance;

// provider: any provider from Syncfusion.AI.Providers.
// readReport, deleteRecords and refund are RunnerTool instances; refund is declared with RequiresApproval: true.
var runner = new SfRunner(provider)
{
    Tools = [readReport, deleteRecords, refund],
    // Who is asking. The policy reads the roles from here.
    Identity = new TenantIdentityContext("acme", "alice", new HashSet<string> { "analyst" }, new Dictionary<string, string>()),
    // Only an admin may use delete_records; other roles never see it and a call is refused.
    Authorization = new SfToolAuthorization([new ToolAuthorizationPolicy("delete_records", RequiredRoles: new HashSet<string> { "admin" })]),
};
```

A tool declared with `RequiresApproval` pauses the run until your app decides.

## Main features

- **Tool authorization:** `SfToolAuthorization` and `ToolAuthorizationPolicy`.
- **Approvals:** `ApprovalDecisionValidator` checks that an approval matches the paused call.
- **Guardrails:** `SfGuardrails`, prompt-injection screening, PII redaction and stream scanning. A safety stage that did not inspect the content says so (`GuardrailEvaluationState`).
- **Audit:** `ComplianceAuditFileSink` and `ComplianceAuditInMemorySink`.
- **Isolation and network safety:** `TenantIsolationGuard`, `SsrfUrlValidator`, `ExecutionCredentialGate`.
- **MCP server:** `SfMcpServer` exposes tools with these controls applied.
- **External policy:** `IOpaPolicyEngine` plugs in an OPA server.

