# Syncfusion AI SDK for .NET

The Syncfusion AI SDK for .NET is a provider-neutral library for building, running, testing, and observing AI agents in .NET applications.

It brings typed tools, model routing, structured output, approvals, guardrails, run records, telemetry, evaluation, and provider integrations into one consistent API.

## Why Syncfusion AI SDK?

- **Type-safe tools** - Define typed tool inputs and outputs with `ContractTool.Create<TInput, TOutput>()`.
- **Provider-neutral agents** - Use OpenAI, Azure OpenAI, Anthropic, Gemini, Amazon Bedrock, Ollama, or Foundry Local through `IAIProvider`.
- **Automatic tool loops** - Run multi-step agents with `SfRunner`, streaming updates, stop conditions, retries, and tool execution.
- **Built-in governance** - Add role-based tool authorization, approval workflows, PII redaction, guardrails, audit sinks, tenant isolation, and network safety checks.
- **Observability and evaluation** - Export OpenTelemetry spans, replay runs, score responses, estimate cost, and inspect traces locally.
- **Testable by default** - Use `DelegateProvider` to supply scripted model behavior without making network calls.

## Requirements

- .NET 8 or later
- A .NET 8.0, .NET 10.0, or .NET 11.0 target framework

## Installation

Install the core runtime, shared contract, and a provider package:

```shell
dotnet add package Syncfusion.AI.Contract
dotnet add package Syncfusion.AI.Core
dotnet add package Syncfusion.AI.Providers
```

Add governance and diagnostics when needed:

```shell
dotnet add package Syncfusion.AI.Governance
dotnet add package Syncfusion.AI.Diagnostics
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
    "get_weather",
    "Get the current weather in a city",
    (input, cancellationToken) => Task.FromResult(
        new WeatherReport(input.City, 21, "sunny")));

var provider = new OllamaProvider
{
    Name = "ollama",
    ModelId = "qwen2.5:1.5b",
    Endpoint = new Uri("http://127.0.0.1:11434")
};

var runner = new SfRunner(provider)
{
    Tools = [getWeather],
    Instructions = "You are a helpful weather assistant.",
    StopWhen = [StopConditions.IsStepCount(5)]
};

var result = await runner.GenerateAsync("What is the weather in Rome?");
Console.WriteLine(result.Text);
```

### Stream an Agent

```csharp
var streaming = runner.Stream("What is the weather in Rome?");

await foreach (var piece in streaming.TextStream)
{
    Console.Write(piece);
}

var finalResult = await streaming.Result;
Console.WriteLine($"\nCompleted in {finalResult.Steps.Count} steps");
```

### Generate Structured Data

```csharp
using Syncfusion.AI.Core;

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
Console.WriteLine($"{weather?.City}: {weather?.TemperatureC} C");
```

### Test Without Network Calls

```csharp
using Syncfusion.AI.Contract;
using Syncfusion.AI.Core;

var provider = new DelegateProvider
{
    Complete = (messages, tools, cancellationToken) =>
        Task.FromResult(new ModelTurn(Text: "The weather is sunny."))
};

var runner = new SfRunner(provider);
var result = await runner.GenerateAsync("What is the weather?");

Console.WriteLine(result.Text);
```

## Models and Providers

Connect the same runner to a local or hosted model provider. Switching providers does not change the agent implementation.

```csharp
using Syncfusion.AI.Providers;

var cloud = new OpenAIProvider
{
    Name = "openai",
    ModelId = "gpt-4o-mini",
    ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
};

var local = new OllamaProvider
{
    Name = "ollama",
    ModelId = "qwen2.5:1.5b",
    Endpoint = new Uri("http://127.0.0.1:11434")
};
```

Supported provider classes include:

- `OpenAIProvider`
- `AzureOpenAIProvider`
- `AnthropicProvider`
- `GeminiProvider`
- `BedrockProvider`
- `OllamaProvider`
- `FoundryLocalProvider`

The provider package also includes embedding models and embedding helpers.

See the [Connecting AI Models guide](https://help.syncfusion.com/ai-sdk/aspnet-core/ai-models/connecting-models) for setup details.

## Routing and Fallback

Use more than one provider and control the route order:

```csharp
var runner = new SfRunner([cloud, local])
{
    Routing = new RouteOptions
    {
        Order = ["openai", "ollama"]
    }
};
```

## Governance

`Syncfusion.AI.Governance` adds policy and safety controls for applications that execute tools or process sensitive content.

- Role-based tool authorization
- Human approval for sensitive tool calls
- Guardrails and prompt-injection screening
- PII detection and redaction
- Network and SQL safety checks
- Compliance audit sinks
- Tenant isolation
- Optional external policy engine integration

```csharp
using Syncfusion.AI.Contract;
using Syncfusion.AI.Core;
using Syncfusion.AI.Governance;

var runner = new SfRunner(provider)
{
    Tools = [deleteRecords],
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

## Diagnostics and Evaluation

`Syncfusion.AI.Diagnostics` helps teams inspect and evaluate agent behavior:

- Replay and score saved runs
- Evaluate tool calls and groundedness
- Detect PII leaks
- Estimate model cost
- Export OpenTelemetry spans
- View traces in a local HTML viewer or MCP trace server

Key APIs include `SfEvalReplay`, `EvalPacks`, `SfOtelExporter`, `TraceExport`, and `SfTraceServer`.

## Package Overview

| Package | Purpose |
| --- | --- |
| [`Syncfusion.AI.Contract`](./packages/Syncfusion.AI.Contract) | Shared types, run records, tools, JSON patch support, governance contracts, errors, and telemetry contracts |
| [`Syncfusion.AI.Core`](./packages/Syncfusion.AI.Core) | Agent runner, routing, context, structured output, streaming, approvals, and run lifecycle |
| [`Syncfusion.AI.Providers`](./packages/Syncfusion.AI.Providers) | OpenAI, Azure OpenAI, Anthropic, Gemini, Bedrock, Ollama, and Foundry Local providers |
| [`Syncfusion.AI.Governance`](./packages/Syncfusion.AI.Governance) | Authorization, approvals, guardrails, PII, audit, SSRF, tenant isolation, and SQL safety |
| [`Syncfusion.AI.Diagnostics`](./packages/Syncfusion.AI.Diagnostics) | Evaluation, cost estimation, trace export, replay, and trace inspection |

## Documentation

- [AI SDK for .NET documentation](https://help.syncfusion.com/ai-sdk/aspnet-core/)
- [Error codes](https://help.syncfusion.com/ai-sdk/aspnet-core/reference/error-codes)
