# AI providers: one base interface, many model services

Requested by the author on 2026-11-28: "Add a base interface for AI providers, and then start researching the shape for OpenRouter." First providers: System One (`docs/specs/system-one/spec.md`) and OpenRouter (`docs/research/openrouter-api.md`). Venice.ai was added the same day (`docs/research/venice-api.md`, ticket 17).

## Why a provider layer

Gooey is built for chat and agentic apps (CONTEXT.md, ADR-0008, ADR-0010), so talking to models is core to its users, not an afterthought. Providers differ in shape: OpenRouter and other OpenAI-compatible services **generate** text, tool calls and structured output, while System One **decides** (typed choices, scores and probabilities). One base interface with optional capability interfaces covers both without forcing either into the other's shape.

## Packages

- `Gooey.Ai`: the interfaces, the shared types, the provider registry and the middleware below. No network code for any specific service.
- `Gooey.Ai.OpenRouter`: OpenRouter, and through its base URL any OpenAI-compatible endpoint (local servers included).
- `Gooey.Ai.SystemOne`: TypeSafe System One.
- `Gooey.Ai.Venice`: Venice.ai, reusing the Chat Completions client and adding `VeniceOptions` (`venice_parameters`), its cost and rate-limit headers, and its error codes.

## The base interface

```csharp
// Planned API (Gooey.Ai). Names and shapes will change as it is built.

/// <summary>A service that runs AI models, such as OpenRouter or System One.</summary>
public interface IAiProvider
{
    /// <summary>Gets the stable identifier of the provider, for example <c>openrouter</c>.</summary>
    string Id { get; }

    /// <summary>Gets the name shown to users.</summary>
    string DisplayName { get; }

    /// <summary>Lists the models this provider offers, with what each one can do.</summary>
    ValueTask<IReadOnlyList<AiModel>> ListModelsAsync(CancellationToken cancellationToken = default);
}

/// <summary>A provider whose models generate messages, tool calls and structured output.</summary>
public interface IChatProvider : IAiProvider
{
    /// <summary>Generates one complete response.</summary>
    Task<ChatResponse> CompleteAsync(ChatRequest request, CancellationToken cancellationToken = default);

    /// <summary>Generates a response as a stream of events, for showing text as it arrives.</summary>
    IAsyncEnumerable<ChatStreamEvent> StreamAsync(ChatRequest request, CancellationToken cancellationToken = default);
}

/// <summary>A provider whose models make typed decisions with probabilities.</summary>
public interface IDecisionProvider : IAiProvider
{
    /// <summary>Asks a set of typed questions about one state and returns an answer for each.</summary>
    Task<DecisionResponse> DecideAsync(DecisionRequest request, CancellationToken cancellationToken = default);
}

/// <summary>A provider that turns text into vectors.</summary>
public interface IEmbeddingProvider : IAiProvider
{
    /// <summary>Returns one embedding per input.</summary>
    Task<EmbeddingResponse> EmbedAsync(EmbeddingRequest request, CancellationToken cancellationToken = default);
}
```

A provider implements every capability interface it supports; callers ask the registry for the capability they need (`providers.Get<IChatProvider>("openrouter")`) instead of casting.

## Shared types (in `Gooey.Ai`)

- **`AiModel`**: id, display name, context length, maximum output, input and output modalities, and `AiCapabilities` flags (`Streaming`, `Tools`, `StructuredOutput`, `Vision`, `Reasoning`, `Decisions`, `Embeddings`), plus optional pricing per million tokens. Filled from each provider's catalog (OpenRouter's `supported_parameters` and `architecture`), so the UI can disable what a model cannot do.
- **`ChatRequest`**: model (or an ordered list of models for fallback), messages, tools, tool choice, response format (a JSON Schema), sampling settings, reasoning effort, maximum output, and **provider options**: a typed, provider-specific object (for example `OpenRouterOptions` with routing preferences) that other providers ignore.
- **`ChatMessage`**: role (`System`, `User`, `Assistant`, `Tool`) and content parts (text, image, file), tool calls, and tool call id.
- **`ChatStreamEvent`**: a `[Union]` struct (per `AGENTS.md`, no boxing) with the cases `TextDelta`, `ReasoningDelta`, `ToolCallDelta`, `Usage`, `Completed` (with finish reason) and `Failed` (with an `AiError`).
- **`AiUsage`**: input, output, cached and reasoning tokens, and cost when the provider reports it.
- **`AiError`**: one normalized kind per failure (`Authentication`, `RateLimited` with `RetryAfter`, `QuotaExceeded`, `ContextTooLong`, `ContentBlocked`, `ProviderUnavailable`, `Timeout`, `InvalidRequest`, `InvalidResponse`, `Cancelled`, `Unknown`) plus the provider's own code and message, so apps handle failures the same way for every provider.
- **`DecisionRequest` and `DecisionResponse`**: a state and named typed questions (yes or no, choice, score, region), answered with values, confidence and probabilities.

## How it connects to Gooey

- **Commands are tools.** The Command registry (ADR-0010) turns registered Commands into `ChatRequest` tools directly, with their generated JSON schemas, and tool calls run through Command Risk and the Agent Badge confirmation (`docs/specs/agent-badge/spec.md`).
- **UI Documents are structured output.** The UI Document schema (ADR-0013) is passed as the response format, so a model can only return a valid UI Document.
- **Streams feed Signals.** A `StreamAsync` loop writes text deltas into a Signal from any thread (ADR-0017), and the Markdown View renders it incrementally (`docs/specs/markdown/spec.md`).
- **Runs are visible.** The optional `Gooey.Agents.Ai` adapter reports provider calls, usage and cost as Spans of Agent Runs, shown in the Run Tree and Run Timeline (`docs/specs/agents/spec.md`).
- **Cost and progress are visible.** Usage and cost flow into the Agent Badge and the Frame Timeline's diagnostics, never into telemetry with message text (ADR-0011).

## Middleware (decorators around any provider)

Each one wraps an `IChatProvider` or `IDecisionProvider` and implements the same interface, so they compose in any order:

- **Retry** with exponential backoff that honors `Retry-After`.
- **Budget**: stops requests past a cost or token limit per session, per Agent or per day.
- **Redaction**: removes configured secrets and personal data from requests before they leave the machine.
- **Recording and replay**: saves requests and responses to files, so tests and the Element Reviewer's Agent pre-review run offline and deterministically.
- **Fallback across providers**: tries another provider when one is unavailable.
- **Logging and metrics** through `System.Diagnostics.Metrics` and `ActivitySource` (ADR-0011), with message text excluded by default.

## Credentials

An `ICredentialSource` supplies keys: Windows Credential Manager, an environment variable for development, OAuth PKCE for user-owned keys (OpenRouter supports it), or **an app backend** that proxies requests so a distributed app never contains a key. Keys are never logged and never part of UI Documents or Automation Snapshots.

## Rules

- **NativeAOT and zero reflection**: all JSON uses `System.Text.Json` source generation; providers are registered through source generators like Extensions (ADR-0006).
- **Nothing on the UI thread**: every call is asynchronous; results reach the UI through Signals.
- **Offline is normal**: every feature built on a provider needs a fallback when no network or no key is available.
- **Replaceable**: apps can implement the interfaces for any other service, and tests use fakes or recorded sessions.

## Next steps

1. Write the OpenRouter client against Chat Completions (see the consequences in `docs/research/openrouter-api.md`), with a streaming parser tested against recorded streams, including keep-alive comments, the final usage chunk and mid-stream errors.
2. Write the System One client and its source generator for question records.
3. Probe both under NativeAOT, as was done for HarfBuzz.
4. Add Venice.ai on the same Chat Completions client (ticket 17), after the Ollama ticket proves that the client serves other endpoints.

## Open questions

- Should audio (speech to text, text to speech) and image generation be capability interfaces in version 1, or later?
- Does Gooey ship a reference proxy server for apps that cannot ship keys?
- Should the Chat Completions wire layer move out of `Gooey.Ai.OpenRouter` into its own package, now that Venice and local endpoints reuse it?
- Which local runtime should be tested as the second OpenAI-compatible endpoint: Ollama, LM Studio, or both?
