# Syncfusion.AI.Governance

Governance controls for the Syncfusion® AI SDK for .NET. It defines what an agent may see and do through role-based tool authorization, approval validation, guardrails, PII redaction, audit sinks, tenant isolation, and network safety checks.

Governance runs inside the application process. It calls an external policy service only when an integration such as OPA is configured.

## Requirements

- .NET 8 or later
- Targets .NET 8.0, .NET 10.0, and .NET 11.0

## Installation

```shell
dotnet add package Syncfusion.AI.Governance
dotnet add package Syncfusion.AI.Core
dotnet add package Syncfusion.AI.Providers
```

## Quick Start: Role-Gated Tools

```csharp
using Syncfusion.AI.Contract;
using Syncfusion.AI.Core;
using Syncfusion.AI.Governance;

var runner = new SfRunner(provider)
{
    Tools = [readReport, deleteRecords, refund],
    Identity = new TenantIdentityContext(
        "acme",
        "alice",
        new HashSet<string> { "analyst" },
        new Dictionary<string, string>()),
    Authorization = new SfToolAuthorization(
    [
        new ToolAuthorizationPolicy(
            "delete_records",
            RequiredRoles: new HashSet<string> { "admin" })
    ])
};
```

A tool declared with `RequiresApproval` pauses the run until the application validates and applies an approval decision.

## Main Features

- **Tool authorization:** `SfToolAuthorization` and `ToolAuthorizationPolicy` gate tool access by role or external policy.
- **Approval validation:** `ApprovalDecisionValidator` verifies that an approval matches the paused tool call.
- **Guardrails:** `SfGuardrails` provides prompt-injection screening, PII redaction, and stream scanning.
- **PII controls:** redact and inspect sensitive content in inputs and generated output.
- **Audit:** `ComplianceAuditFileSink` and `ComplianceAuditInMemorySink` record governed run activity.
- **Tenant isolation:** `TenantIsolationGuard` limits access across tenant and identity boundaries.
- **Network safety:** `SsrfUrlValidator` and `ExecutionCredentialGate` reduce SSRF and credential risks.
- **MCP server:** `SfMcpServer` exposes governed tools through the MCP server integration.
- **External policy:** `IOpaPolicyEngine` integrates an application with an OPA policy service.

## Documentation

- [AI SDK for .NET documentation](https://help.syncfusion.com/ai-sdk/aspnet-core/)
- [Error codes](https://help.syncfusion.com/ai-sdk/aspnet-core/reference/error-codes)

