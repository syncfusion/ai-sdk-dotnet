# Syncfusion.AI.Contract

The shared contract layer of the Syncfusion® AI SDK for .NET. It defines run records, messages, typed tools, provider interfaces, governance contracts, telemetry types, and error codes used by the SDK packages.

## Requirements

- .NET 8 or later
- Targets .NET 8.0, .NET 10.0, and .NET 11.0

## Installation

```shell
dotnet add package Syncfusion.AI.Contract
```

## Define a Typed Tool

```csharp
using Syncfusion.AI.Contract;

public sealed record WeatherInput(string City);
public sealed record WeatherReport(string City, int TemperatureC, string Sky);

var getWeather = ContractTool.Create<WeatherInput, WeatherReport>(
    "get_weather",
    "Get the current weather in a city",
    (input, cancellationToken) => Task.FromResult(
        new WeatherReport(input.City, 21, "sunny")));
```

The input type supplies the tool JSON schema. The typed output is serialized and supplied to subsequent model calls.

## Create a Delegate Provider

Use the contract types to implement or simulate an AI provider:

```csharp
using Syncfusion.AI.Contract;

IAIProvider provider = new TestProvider();

public sealed class TestProvider : IAIProvider
{
    public string Name => "test";
    public string ModelId => "test-model";
    public string Kind => "custom";
    public bool IsLocalOrOnPrem => true;

    public Task<ModelTurn> CompleteAsync(
        IReadOnlyList<RunMessage> messages,
        IReadOnlyList<ToolDeclaration> tools,
        CancellationToken cancellationToken)
        => Task.FromResult(new ModelTurn(Text: "The weather is sunny."));
}
```

`DelegateProvider` in `Syncfusion.AI.Core` provides a simpler function-based test provider.

## Main Features

- **Run records:** `RunRecord`, `RunMessage`, `RunUpdate`, and run lifecycle types.
- **Typed tools:** `ContractTool`, `ToolDeclaration`, tool calls, approvals, and reversibility metadata.
- **Model interfaces:** `IAIProvider`, `IStreamingAIProvider`, `ModelTurn`, `ModelChunk`, and model capabilities.
- **Structured output:** `OutputSchema`, `OutputKind`, and structured run output types.
- **Governance contracts:** `IToolAuthorizationEnforcer`, `IGuardrailPipeline`, `IComplianceAuditSink`, and tenant identity types.
- **Context and feedback:** shared context, run feedback, and annotation contracts.
- **Errors:** `AIException`, `AIErrorCodes`, and structured error metadata.
- **Telemetry:** usage and run telemetry contracts shared across the SDK.

The contract package is the foundational dependency for the `Syncfusion.AI.*` packages.

## Documentation

- [AI SDK for .NET documentation](https://help.syncfusion.com/ai-sdk/aspnet-core/)
- [Error codes](https://help.syncfusion.com/ai-sdk/aspnet-core/reference/error-codes)

