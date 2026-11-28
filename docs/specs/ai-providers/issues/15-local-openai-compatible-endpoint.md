# 15: A local OpenAI-compatible endpoint (Ollama)

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** a developer points the same client at a local Ollama server by changing its base URL, and completes and streams replies from a local model with no key and no internet. This proves that the client serves any OpenAI-compatible endpoint, not only OpenRouter.

- [ ] The chat client takes a base URL and works without a key when the endpoint needs none.
- [ ] OpenRouter-only fields are omitted when talking to another endpoint, and responses without OpenRouter fields (such as cost) parse cleanly.
- [ ] Models are listed from the endpoint's own model list, with capability flags set conservatively where the endpoint does not report them.
- [ ] Tests run against recorded Ollama responses and streams; one manual check against a running Ollama is recorded in this file.
