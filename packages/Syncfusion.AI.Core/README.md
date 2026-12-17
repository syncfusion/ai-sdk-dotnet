# Syncfusion.AI.Core

The agent runner of the Syncfusion® AI SDK for .NET: model calls, tools with approval, provider routing and fallback, context assembly, structured output, streaming and the run lifecycle.

## Install

```bash
dotnet add package Syncfusion.AI.Core
dotnet add package Syncfusion.AI.Providers
```

Requires .NET 8 or later.

## Quick start: a weather agent

A typed tool, `GenerateAsync`, `Stream` and `StopWhen`.

```csharp
using Syncfusion.AI.Contract;
using Syncfusion.AI.Core;
using Syncfusion.AI.Providers;

public sealed record WeatherInput(string City);
public sealed record WeatherReport(string City, int TemperatureC, string Sky);

var getWeather = ContractTool.Create<WeatherInput, WeatherReport>(
    "get_weather", "Get the current weather in a city",
    (input, _) => Task.FromResult(new WeatherReport(input.City, 21, "sunny")));

var provider = new OllamaProvider { Endpoint = new Uri("http://127.0.0.1:11434"), ModelId = "qwen2.5:1.5b" };

// The loop ends when the model answers, or after 5 steps.
var runner = new SfRunner(provider) {
    Tools = [getWeather],
    Instructions = "You answer weather questions. Use the get_weather tool.",
    StopWhen = [StopConditions.IsStepCount(5)] };

// GenerateAsync: wait for the whole answer.
var result = await runner.GenerateAsync("What is the weather in Rome?");
Console.WriteLine($"{result.Text} {result.Usage.TotalTokens}");

// Stream: read the text as it is written, then the same result.
var streaming = runner.Stream("What is the weather in Rome?");
await foreach (var piece in streaming.TextStream) Console.Write(piece);
Console.WriteLine($" ({(await streaming.Result).Steps.Count} steps)");
```

## Main features

- **One model interface:** `SfRunner` takes any `Syncfusion.AI.Contract.IAIProvider`. The built-in provider classes implement it, and `new DelegateProvider { Complete = ... }` wraps a function you write, including an `IChatClient`.
- **Fallback:** `new SfRunner([primary, backup]) { Routing = new RouteOptions { Order = ["primary", "backup"] } }`. `runner.GetProvider("primary")` returns the instance.
- **Tools with approval:** a tool declared with `RequiresApproval` pauses the run until your app decides, then resumes.
- **Stop conditions:** `StopConditions.IsStepCount(n)` and the others end a tool loop.
