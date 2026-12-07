# 02: Complete one chat request through OpenRouter

Status: resolved
Type: task
Blocked by: 01

**What to build:** a developer sends a list of text messages to a model through OpenRouter and gets the complete reply back, with token usage and cost. This adds the chat capability to `Gooey.Ai` and creates `Gooey.Ai.OpenRouter`, starting with Chat Completions as `docs/research/openrouter-api.md` recommends.

- [x] `Gooey.Ai` gains the chat provider interface, a chat request with model and text messages, the message roles, a complete response with its finish reason, and the usage type with input, output, cached and reasoning tokens and cost.
- [x] `Gooey.Ai.OpenRouter` implements the chat provider against Chat Completions with Bearer authentication, using the credential source from ticket 01.
- [x] Provider-specific settings travel in a typed OpenRouter options object on the request, which other providers ignore.
- [x] All JSON uses `System.Text.Json` source generation, with no reflection.
- [x] Tests run against a fake HTTP handler with recorded bodies, needing no network or key.
- [x] A NativeAOT smoke app publishes without trim or AOT warnings and completes one request when a key is present.

## Progress

Done. `ListModelsAsync` returns the id, name and limits from `GET /models`; mapping `supported_parameters` to capabilities stays with ticket 04. Errors are mapped by HTTP status and `metadata.error_type`, including an error inside a 200 body; retry policy stays with ticket 07. The smoke app is `samples/Gooey.Ai.Smoke`, which CI publishes with `win-x64`; it was also published and run here on linux-x64 without warnings.
