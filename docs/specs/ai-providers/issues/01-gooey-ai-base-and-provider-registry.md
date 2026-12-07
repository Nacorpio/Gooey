# 01: Gooey.Ai base and provider registry

Status: resolved
Type: task
Blocked by: core-framework 01

**What to build:** the provider-neutral base that every AI provider builds on, so the OpenRouter client, the System One client and app-written providers share one shape. An app registers providers and asks the registry for the capability it needs by provider ID, instead of casting. This ticket owns the `Gooey.Ai` package; System One and OpenRouter widen it rather than each creating their own.

- [x] `Gooey.Ai` contains the base provider interface (stable ID, display name, listing models), the shared model type with its capability flags, and the normalized error type with every kind the spec lists.
- [x] A credential source interface, with an environment-variable source for development; keys never appear in logs, exceptions or `ToString` output.
- [x] A provider registry returns a provider by ID and capability, and reports clearly when the provider does not exist or lacks that capability.
- [x] The package contains no network code for any specific service.
- [x] Tests use a fake provider through the public API only.

## Notes

- The capability interfaces (`IChatProvider`, `IDecisionProvider`, `IEmbeddingProvider`) and the types they need are left to the tickets that build them. The registry already returns any interface that extends `IAiProvider`.
- `AiModel` holds the ID, display name, capability flags, context length and maximum output. Modalities and pricing arrive with the model catalog (ticket 04).
- `AiError` is the normalized error record; an exception type that wraps it is left to the error mapping ticket (07).
