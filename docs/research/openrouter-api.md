# OpenRouter API: research notes for a Gooey provider

Researched on 2026-11-28 from OpenRouter's official documentation, as the second provider of the AI provider layer (`docs/specs/ai-providers/spec.md`). The documentation changes often; check `https://openrouter.ai/openapi.json` before writing code against any detail below.

## Sources

Read: quickstart, API reference overview, the documentation indexes (`/docs/llms.txt` and its two sub-indexes), streaming, authentication, errors and debugging, limits, provider selection, model fallbacks, list models, structured outputs, tool calling, generation stats, prompt caching, reasoning tokens. Several long pages were read only in part. Not read: the full Chat Completions reference, the multimodal pages (PDF, audio, video), usage accounting, the Responses API sub-pages, server tools. Facts from those are marked "(index only)".

## What OpenRouter is

One API in front of many model vendors and the providers that host them. A request names a model (`vendor/model`); OpenRouter picks a hosting provider, falls back to others on failure, and bills one account.

## Endpoints

- Base URL: `https://openrouter.ai/api/v1`. In-region bases exist for EU (`https://eu.openrouter.ai/api/v1`, business plans) and US.
- `POST /chat/completions`: OpenAI-compatible Chat Completions, with additions.
- `POST /responses`: an OpenAI Responses-style API; the quickstart now leads with it.
- `POST /messages`: Anthropic Messages-compatible (base `https://openrouter.ai/api`, without `/v1`).
- `GET /models`: model catalog with capabilities and prices.
- `GET /generation?id=gen-...`: cost and timing of one generation. Every response carries the id in the `X-Generation-Id` header.
- `GET /key`: the current key's limits and usage.
- Also listed (index only): embeddings, images, videos, audio speech and transcription, rerank, files, batches, presets, OAuth.

## Authentication

- `Authorization: Bearer <key>`; keys look like `sk-or-v1-` followed by 64 hex characters. Anthropic-style clients may send `x-api-key`.
- Short-lived access tokens (JWT, at most 15 minutes) and OAuth PKCE for user-owned keys are supported, which matters for desktop apps that should not ship a key.
- Optional attribution headers: `HTTP-Referer` (app URL) and `X-OpenRouter-Title` (app name; `X-Title` is also accepted).
- Each key can have its own credit limit; the documentation recommends always setting one.

## Chat Completions request

OpenAI fields: `model`, `messages`, `stream`, `max_tokens`, `temperature`, `top_p`, `stop`, `seed`, `frequency_penalty`, `presence_penalty`, `logit_bias`, `top_logprobs`, `response_format`, `tools`, `tool_choice`, `user`.

OpenRouter additions:

- `models`: fallback model list, tried in order on any error (context length, moderation, rate limit, downtime). The response's `model` is the one used, and billing follows it.
- `provider`: routing preferences, see below.
- `reasoning`: `{ effort, max_tokens, exclude, enabled }`, with `effort` from `none` and `minimal` up to `max`.
- `plugins`: for example `file-parser` (PDF), `web`, `response-healing` (repairs malformed JSON).
- `session_id` (or the `x-session-id` header): keeps follow-ups on the same provider for 60 minutes, which helps prompt caching.
- `cache_control` on content blocks for providers with explicit caching (Anthropic style, at most 4 breakpoints); several providers cache automatically.
- Sampling extras: `top_k`, `min_p`, `top_a`, `repetition_penalty`.
- Parameters a model does not support are **ignored, not rejected**.

Message content parts: `{ type: "text", text }` and `{ type: "image_url", image_url: { url, detail } }` (a URL or a base64 data URL). Tool results are `role: "tool"` messages with `tool_call_id`.

## Chat Completions response

- `id` (`gen-...`), `object`, `created`, `model`, `provider` (which host served it), `choices[]`, `usage`.
- Each choice: `message` with `role`, `content`, `refusal`, `reasoning` (text), `reasoning_details[]`, `tool_calls[]`; plus `finish_reason` normalized to `stop`, `length`, `tool_calls`, `content_filter` or `error`, and the provider's raw `native_finish_reason`.
- `usage`: `prompt_tokens`, `completion_tokens`, `total_tokens`, `prompt_tokens_details` (`cached_tokens`, `cache_write_tokens`), `completion_tokens_details` (`reasoning_tokens`), and **`cost`** in credits, with `cost_details`.
- A request that fails after headers were sent can return **HTTP 200 with an `error` field and no `choices`**, so a client must check the body even on success.

## Streaming

- Server-sent events: `data: <json>` lines, ending with `data: [DONE]`.
- **Comment lines** such as `: OPENROUTER PROCESSING` are keep-alives; a client must skip every line that starts with `:`.
- Chunks are `chat.completion.chunk` objects with `choices[].delta` (content, `reasoning_details`, tool call fragments).
- **Usage arrives in one last chunk** before `[DONE]`. Unlike OpenAI, that chunk has a non-empty `choices` array with an empty delta and repeats the `finish_reason`.
- **Errors mid-stream** keep HTTP status 200: a chunk with a top-level `error` (`code`, `message`, `metadata.error_type`) and `finish_reason: "error"`, after which the stream ends.
- Closing the connection cancels; upstream billing stops only for providers that support cancellation.

## Tool calling

- Request: `tools: [{ type: "function", function: { name, description, parameters } }]`, with `parameters` a JSON Schema; `tool_choice` is `none`, `auto` or a named function.
- Response: `message.tool_calls: [{ id, type: "function", function: { name, arguments } }]` (arguments as a JSON string), `finish_reason: "tool_calls"`.
- Follow-up: send the assistant message with its `tool_calls` back, then one `tool` message per call; keep `tools` in every request.
- The Responses API uses a flatter shape (`{ type: "function", name, ... }`, output items of type `function_call` with `call_id`, results as `function_call_output`).

## Structured output

- Chat: `response_format: { type: "json_schema", json_schema: { name, strict, schema } }` or `{ type: "json_object" }`. The JSON arrives as a string in `message.content`.
- Support varies per model and provider: check `supported_parameters` for `structured_outputs`, and set `provider.require_parameters: true` so OpenRouter routes only to providers that honor it. `strict` is best effort.

## Models catalog (`GET /models`)

- Filters: `supported_parameters`, `input_modalities`, `output_modalities`, price ranges, `context`, `sort`, `q`, paging with `offset` and `limit`.
- Each model: `id`, `canonical_slug`, `name`, `description`, `created`, `context_length`, `architecture` (`input_modalities`, `output_modalities`, `tokenizer`), `pricing` (USD per token as strings: `prompt`, `completion`, `request`, `image`, `input_cache_read`, `input_cache_write`, `internal_reasoning`, ...), `top_provider` (`context_length`, `max_completion_tokens`, `is_moderated`), `per_request_limits`, `supported_parameters[]` (`tools`, `structured_outputs`, `reasoning`, `seed`, ...), `default_parameters`, `reasoning` (supported efforts), `expiration_date`, `knowledge_cutoff`.
- Model names also come as aliases (`~vendor/family-latest`) and variants (`:free`, `:nitro`, `:floor`, `:thinking`, `:online`, ...).

## Provider routing (`provider` object)

`order`, `only`, `ignore`, `allow_fallbacks` (default true), `require_parameters`, `data_collection` (`allow` or `deny`), `zdr` (zero data retention only), `quantizations`, `sort` (`price`, `throughput`, `latency`), `preferred_min_throughput`, `preferred_max_latency`, `max_price`. Without `sort`, OpenRouter balances price, speed, reliability and tool-call quality itself.

## Errors and limits

- Body: `{ "error": { "code", "message", "metadata" } }`; the HTTP status equals `code` before processing starts.
- Codes: 400, 401, 402 (out of credits or in-flight budget), 403 (moderation, guardrail or budget limit), 408, 429, 502 (model down), 503 (no provider meets the routing requirements).
- `metadata.error_type` gives a stable category: `context_length_exceeded`, `rate_limit_exceeded`, `payment_required`, `content_policy_violation`, `provider_unavailable`, `provider_overloaded`, `timeout`, `authentication`, `invalid_request`, and more.
- `Retry-After` is sent on 429, 503 and some 402s. Free models are limited to 20 requests per minute and a daily cap. Successful responses carry no rate-limit headers.

## SDKs

Official SDKs: TypeScript, Python and Go, plus agent SDKs for TypeScript and Python. **No .NET SDK.** OpenAI-compatible clients work when pointed at the base URL, but they drop OpenRouter's additions (fallbacks, routing, reasoning details, cost).

## Consequences for Gooey

1. **Implement Chat Completions first.** It is the most stable shape, and the same client then also serves other OpenAI-compatible endpoints (local servers such as Ollama or LM Studio, and other gateways) with a different base URL. Add the Responses API later as a second wire format behind the same interface.
2. **Write our own NativeAOT client** with source-generated JSON; there is no .NET SDK, and generic OpenAI clients lose the OpenRouter fields.
3. **The streaming parser must handle** comment lines, the final usage chunk with non-empty `choices`, mid-stream errors at status 200, and error bodies inside 200 responses.
4. **Capabilities come from the catalog.** `supported_parameters` and `architecture` fill the provider-neutral capability flags per model, so the UI can disable image upload or structured output for models without them.
5. **Cost is first class.** `usage.cost` and the generation endpoint let Gooey show cost per message and per Agent session, for example in the Agent Badge.
6. **Routing options stay OpenRouter-specific**, in a typed options object that the provider-neutral request carries, rather than in the common interface.
7. **Keys**: OAuth PKCE lets a desktop app obtain a user-owned key without the developer shipping one.
