# Syncfusion.AI.Diagnostics

Evaluation and observability for the Syncfusion® AI SDK for .NET. Replay saved runs, score agent behavior, sample completed runs, estimate cost, export OpenTelemetry spans, and inspect traces locally.

## Requirements

- .NET 8 or later
- Targets .NET 8.0, .NET 10.0, and .NET 11.0

## Installation

```shell
dotnet add package Syncfusion.AI.Diagnostics
dotnet add package Syncfusion.AI.Core
dotnet add package Syncfusion.AI.Contract
```

## Replay a Run

```csharp
using Syncfusion.AI.Diagnostics;

var replayed = await SfEvalReplay.ReplayAsync(
    savedRunRecord,
    async (input, cancellationToken) =>
        await runner.RunAsync(input, cancellationToken),
    result => result.Status == RunStatus.Completed);
```

## Export a Local Trace

```csharp
var json = JsonSerializer.Serialize(
    replayed,
    JsonWireFormat.Options);

var result = TraceExport.Build(
    [new TraceExportInput("run-1.json", json)],
    TraceExportRedaction.None);
```

Trace export writes saved runs to an offline viewer and applies redaction before prompts or generated content are included.

## Main Features

- **Scorers:** `RunStatusSpanScorer`, `ToolCallEquivalenceScorer`, `GroundednessScorer`, `CitationAnchorScorer`, `PiiLeakAbsenceScorer`, and `OnlineQualityScorer`.
- **Evaluation packs:** `EvalPacks` groups ready-made scorers; `IEvalScorer` is the extension point.
- **Replay:** `SfEvalReplay` and `ReplayController` replay saved runs through a configured provider.
- **Judges and roll-ups:** `EvalCriteriaJudge` and `EvalRollupSummary` produce evaluation results and summaries.
- **OpenTelemetry:** `SfOtelExporter` exports agent spans without exporting user prompt text.
- **Local trace server:** `SfTraceServer` exposes saved runs for local inspection and MCP tools.
- **Trace export:** `TraceExport` writes saved runs to an offline HTML viewer with configurable redaction.
- **Cost and quality:** use diagnostics types to estimate usage cost and evaluate production samples.

## Documentation

- [AI SDK for .NET documentation](https://help.syncfusion.com/ai-sdk/aspnet-core/)
- [Error codes](https://help.syncfusion.com/ai-sdk/aspnet-core/reference/error-codes)

