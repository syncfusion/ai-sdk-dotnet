# Install and quick start

## Requirements

A .NET SDK that targets .NET 8 or later. The packages are built for net8.0, net10.0 and net11.0.

## Install

```bash
dotnet add package Syncfusion.AI.Contract
dotnet add package Syncfusion.AI.Core
dotnet add package Syncfusion.AI.Providers
```

Add `Syncfusion.AI.Governance` for guardrails and tool authorization, and `Syncfusion.AI.Diagnostics` for trace export and evaluation. `Syncfusion.AI.Testing` is for the SDK's own tests.

## Run an agent

This agent calls one tool. It needs a local Ollama server; replace the provider settings to use another model.

```csharp
using Syncfusion.AI.Contract;
using Syncfusion.AI.Core;
using Syncfusion.AI.Providers;

public sealed record WeatherInput(string City);
public sealed record WeatherReport(string City, int TemperatureC, string Sky);

var getWeather = ContractTool.Create<WeatherInput, WeatherReport>(
    "get_weather", "Get the current weather in a city",
    (input, _) => Task.FromResult(new WeatherReport(input.City, 21, "sunny")));

var provider = new OllamaProvider { Name = "local", ModelId = "qwen2.5:1.5b", Endpoint = new Uri("http://127.0.0.1:11434") };

var runner = new SfRunner(provider) {
    Tools = [getWeather],
    Instructions = "You answer weather questions. Use the get_weather tool.",
    StopWhen = [StopConditions.IsStepCount(5)] };

var result = await runner.GenerateAsync("What is the weather in Rome?");
Console.WriteLine(result.Text);
```

## Next steps

- Package guides: <https://help.syncfusion.com/ai-sdk/dotnet/>
- Exceptions carry a `DocsUrl` that links to <https://help.syncfusion.com/ai-sdk/aspnet-core/reference/error-codes>.
