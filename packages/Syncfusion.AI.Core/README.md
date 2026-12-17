# Syncfusion.AI.Core

The agent runtime of the Syncfusion® AI SDK for .NET. `SfRunner` coordinates model calls, tools, streaming, approvals, provider routing, context assembly, structured output, and the run lifecycle.

## Requirements

- .NET 8 or later
- Targets .NET 8.0, .NET 10.0, and .NET 11.0

## Installation

```shell
dotnet add package Syncfusion.AI.Core
dotnet add package Syncfusion.AI.Contract
dotnet add package Syncfusion.AI.Providers
```

## Quick Start

### Run a Tool-Calling Agent

```csharp
using Syncfusion.AI.Contract;
using Syncfusion.AI.Core;
using Syncfusion.AI.Providers;

public sealed record WeatherInput(string City);
public sealed record WeatherReport(string City, int TemperatureC, string Sky);

var getWeather = ContractTool.Create<WeatherInput, WeatherReport>(
    "get_weather", "Get the current weather in a city",
    (input, _) => Task.FromResult(new WeatherReport(input.City, 21, "sunny")));

var provider = new OllamaProvider
{
    Endpoint = new Uri("http://127.0.0.1:11434"),
    ModelId = "qwen2.5:1.5b"
};

var runner = new SfRunner(provider)
{
    Tools = [getWeather],
    Instructions = "You answer weather questions. Use the get_weather tool.",
    StopWhen = [StopConditions.IsStepCount(5)]
};

var result = await runner.GenerateAsync("What is the weather in Rome?");
Console.WriteLine(result.Text);
```

### Stream the Result

```csharp
var streaming = runner.Stream("What is the weather in Rome?");

await foreach (var piece in streaming.TextStream)
{
    Console.Write(piece);
}

var finalResult = await streaming.Result;
Console.WriteLine($"\nCompleted in {finalResult.Steps.Count} steps");
```

### Return Structured Data

```csharp
public sealed record WeatherAnswer(
    string City,
    int TemperatureC,
    string Sky);

var runner = new SfRunner(provider)
{
    OutputSchema = Output.Object<WeatherAnswer>()
};

var result = await runner.GenerateAsync("Return the weather in Paris.");
var weather = result.OutputAs<WeatherAnswer>();
```

### Test Without a Network Connection

```csharp
var provider = new DelegateProvider
{
    Complete = (messages, tools, cancellationToken) =>
        Task.FromResult(new ModelTurn(Text: "The weather is sunny."))
};

var runner = new SfRunner(provider);
var result = await runner.GenerateAsync("What is the weather?");
```

## Routing and Fallback

```csharp
var runner = new SfRunner([primary, backup])
{
    Routing = new RouteOptions
    {
        Order = ["primary", "backup"]
    }
};

var primaryProvider = runner.GetProvider("primary");
```

## Main Features

- **One model interface:** `SfRunner` accepts any `IAIProvider`. `DelegateProvider` adapts functions and test code.
- **Fallback routing:** configure provider order and run fallback behavior with `RouteOptions`.
- **Typed tools:** pass `ContractTool.Create<TInput, TOutput>()` instances through `Tools`.
- **Approvals:** tools with `RequiresApproval` pause runs until the application resumes them.
- **Stop conditions:** use `StopConditions.IsStepCount(n)` and the other stop conditions to control tool loops.
- **Streaming:** use `TextStream`, `Updates`, `PartialOutput`, or `Result` from `RunStreamResult`.
- **Structured output:** validate and deserialize object, array, choice, JSON, and text answers.
- **Run lifecycle:** inspect status, steps, usage, finish reason, errors, and run records.
- **Governance integration:** configure authorization, guardrails, approval validation, audit, context, and telemetry.

## Documentation

- [Core package guide](https://help.syncfusion.com/ai-sdk/aspnet-core/ai-core)
- [AI SDK for .NET documentation](https://help.syncfusion.com/ai-sdk/aspnet-core/)
