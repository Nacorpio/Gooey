# 05: Structured output

Status: resolved
Type: task
Blocked by: 02

**What to build:** a developer passes a JSON Schema as the response format and gets back output that matches it, or a clear error when the model's output does not. This is how UI Documents (ADR-0013) will later be requested, with their schema as the response format.

- [x] A chat request can carry a response format with a JSON Schema, sent in the form OpenRouter expects.
- [x] The response is validated against the schema, and output that does not match surfaces as an invalid-response error with the reason.
- [x] Requests with a response format to a model whose catalog entry lacks structured output are rejected before they are sent.
- [x] Tests cover matching output, non-matching output and an unsupported model.
