# 04: Model catalog

Status: resolved
Type: task
Blocked by: 02

**What to build:** an app lists the models OpenRouter offers and knows what each can do, so its UI can disable image upload, tools or structured output for models without them.

- [x] Listing models reads OpenRouter's catalog into the shared model type: ID, display name, context length, maximum output, input and output modalities, and pricing per million tokens.
- [x] Capability flags (streaming, tools, structured output, vision, reasoning) are filled from the catalog's supported parameters and architecture.
- [x] The catalog is cached for a configurable time, so the UI does not refetch it on every use.
- [x] Tests run against a recorded catalog response and check the flags for models with and without each capability.

## Progress

Done. `AiModel` gains `InputModalities`, `OutputModalities` (a flags enum `AiModalities`) and `Pricing` (`AiPricing`, per million tokens) as init properties, so the positional constructor is unchanged. `Streaming` is set for every model that writes text, `Vision` for an image input, and `Tools`, `StructuredOutput` and `Reasoning` from `supported_parameters`; `response_format` alone (JSON mode) is not structured output. A negative price, which OpenRouter uses for models priced by the host, gives `Pricing` of `null`. The cache is `OpenRouterProviderOptions.ModelCacheDuration` (one hour), with `ClearModelCache()`. The catalog request still sends the key, though OpenRouter's catalog is public.
