# Syncfusion.AI.Providers

The model connectors of the Syncfusion® AI SDK for .NET: OpenAI, Azure OpenAI, Anthropic, Gemini, Amazon Bedrock, Ollama and Foundry Local, one provider class each, plus embeddings.

## Install

```bash
dotnet add package Syncfusion.AI.Core
dotnet add package Syncfusion.AI.Providers
```

Requires .NET 8 or later.

## Quick start

Build a provider and pass it to the runner. Switching model vendors changes only the provider.

```csharp
using Syncfusion.AI.Core;
using Syncfusion.AI.Providers;

var local = new OllamaProvider { Name = "ollama", Endpoint = new Uri("http://127.0.0.1:11434"), ModelId = "qwen2.5:1.5b" };
var cloud = new OpenAIProvider { Name = "openai", ModelId = "gpt-4o-mini", ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") };

var runner = new SfRunner(local);
// Or fall back from one provider to the next:
var resilient = new SfRunner([cloud, local]) { Routing = new RouteOptions { Order = ["openai", "ollama"] } };
```

## Main features

- **Provider classes:** `OpenAIProvider`, `AzureOpenAIProvider`, `AnthropicProvider`, `GeminiProvider`, `BedrockProvider`, `OllamaProvider`, `FoundryLocalProvider`. Each implements `IAIProvider`.
- **Embeddings:** `Embeddings` with `OpenAIEmbeddingOptions` and `AzureOpenAIEmbeddingOptions`, plus retry options.
- **Capabilities:** `ModelCapabilities` reports what a model supports.

Learn more in the [connecting AI models guide](https://help.syncfusion.com/ai-sdk/aspnet-core/ai-models/connecting-models)
