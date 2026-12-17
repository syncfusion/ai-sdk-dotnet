# Syncfusion.AI.Diagnostics

See and check agent runs, for the Syncfusion® AI SDK for .NET: replay saved runs, score them with evaluation packs, sample completed runs, track cost, export OpenTelemetry spans and inspect traces locally.

## Install

```bash
dotnet add package Syncfusion.AI.Core
dotnet add package Syncfusion.AI.Diagnostics
```

Requires .NET 8 or later.

## Main features

- **Scorers:** `RunStatusSpanScorer`, `ToolCallEquivalenceScorer`, `GroundednessScorer`, `CitationAnchorScorer`, `PiiLeakAbsenceScorer` and `OnlineQualityScorer` (samples production runs). Bundles are in `EvalPacks`; `IEvalScorer` is the extension point.
- **Replay:** `SfEvalReplay` and `ReplayController` replay saved runs.
- **Judges and roll-ups:** `EvalCriteriaJudge` and `EvalRollupSummary`.
- **OpenTelemetry:** `SfOtelExporter` exports spans; user text is not exported.
- **Local trace server:** `SfTraceServer` exposes saved runs to tools.
- **Trace export:** `TraceExport` writes saved runs to an offline viewer, with redaction.

