# Syncfusion.AI.Providers

The model connector package for the Syncfusion® AI SDK for .NET. It provides provider classes for OpenAI, Azure OpenAI, Anthropic, Gemini, Amazon Bedrock, Ollama, and Foundry Local, plus embedding support.

## Requirements

- .NET 8 or later
- Targets .NET 8.0, .NET 10.0, and .NET 11.0

## Installation

```shell
dotnet add package Syncfusion.AI.Providers
dotnet add package Syncfusion.AI.Core
dotnet add package Syncfusion.AI.Contract
```

## Quick Start

Build a provider and pass it to `SfRunner`. Switching model vendors does not change the agent implementation.

```csharp
using Syncfusion.AI.Core;
using Syncfusion.AI.Providers;

var local = new OllamaProvider
{
    Name = "ollama",
    Endpoint = new Uri("http://127.0.0.1:11434"),
    ModelId = "qwen2.5:1.5b"
};

var cloud = new OpenAIProvider
{
    Name = "openai",
    ModelId = "gpt-4o-mini",
    ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
};

var runner = new SfRunner(local);

var resilient = new SfRunner([cloud, local])
{
    Routing = new RouteOptions
    {
        Order = ["openai", "ollama"]
    }
};
```

## Embeddings

```csharp
using Syncfusion.AI.Providers;

var options = new OpenAIEmbeddingOptions
{
    ModelId = "text-embedding-3-small",
    ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
};
```

Azure OpenAI embedding options and retry settings are also included in the provider package.

## Main Features

- **Provider classes:** `OpenAIProvider`, `AzureOpenAIProvider`, `AnthropicProvider`, `GeminiProvider`, `BedrockProvider`, `OllamaProvider`, and `FoundryLocalProvider`.
- **Shared provider interface:** every built-in provider implements `IAIProvider` and can be used by `SfRunner`.
- **Streaming:** providers can implement streaming through the shared contract package.
- **Embeddings:** OpenAI and Azure OpenAI embedding options and retry support.
- **Model capabilities:** `ModelCapabilities` reports structured output and model feature support.
- **Routing:** named providers can be ordered with `RouteOptions` for fallback and failover.

Learn more in the [Connecting AI Models guide](https://help.syncfusion.com/ai-sdk/aspnet-core/ai-models/connecting-models).
