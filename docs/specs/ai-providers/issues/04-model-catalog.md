# 04: Model catalog

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** an app lists the models OpenRouter offers and knows what each can do, so its UI can disable image upload, tools or structured output for models without them.

- [ ] Listing models reads OpenRouter's catalog into the shared model type: ID, display name, context length, maximum output, input and output modalities, and pricing per million tokens.
- [ ] Capability flags (streaming, tools, structured output, vision, reasoning) are filled from the catalog's supported parameters and architecture.
- [ ] The catalog is cached for a configurable time, so the UI does not refetch it on every use.
- [ ] Tests run against a recorded catalog response and check the flags for models with and without each capability.
