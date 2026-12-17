# Syncfusion.AI.Contract

The shared types of the Syncfusion® AI SDK for .NET: run records, messages, typed tools, JSON patches, feedback records and the error codes. Every other `Syncfusion.AI.*` package depends on it and on nothing else.

## Install

```bash
dotnet add package Syncfusion.AI.Contract
```

Requires .NET 8 or later.

## Define a typed tool

```csharp
using Syncfusion.AI.Contract;

public sealed record WeatherInput(string City);
public sealed record WeatherReport(string City, int TemperatureC, string Sky);

// The input type gives the model its schema; the report is sent to the model as JSON.
var getWeather = ContractTool.Create<WeatherInput, WeatherReport>(
    "get_weather", "Get the current weather in a city",
    (input, _) => Task.FromResult(new WeatherReport(input.City, 21, "sunny")));
```

## What it gives you

- **Run records:** `RunRecord`, `RunMessage` and the run update events, validated by the shared `run.schema.json`.
- **Tools:** `ContractTool`, `ToolDeclaration`, approval and reversibility fields.
- **Model interface:** `IAIProvider` and `IStreamingAIProvider`, the interfaces `SfRunner` and the provider classes share.
- **Governance hooks:** `IToolAuthorizationEnforcer`, `IGuardrailPipeline`, `IComplianceAuditSink`.
- **Errors:** `AIException` and `AIErrorCodes`.
- **Telemetry:** the SDK reports anonymous usage events in development builds only, never prompts, tool names, model ids, endpoints or keys. Opt out with `Syncfusion.Telemetry.Telemetry.Disable()` before first use.

