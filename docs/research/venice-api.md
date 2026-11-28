# Venice.ai API: research notes for a Gooey provider

Researched on 2026-11-28 from Venice's official documentation, as the third provider of the AI provider layer (`docs/specs/ai-providers/spec.md`). Requested by the author: "Also add Venice.ai as an AI provider according to the docs provided at `https://docs.venice.ai/api-reference/endpoint/chat/completions`." The documentation changes often; check the OpenAPI schema on the chat completions page before writing code against any detail below.

## Sources

Read: chat completions (`/api-reference/endpoint/chat/completions`, partly as a summary), the documentation index (`/llms.txt`), list models (`/api-reference/endpoint/models/list`, partly as a summary), rate limiting, and error codes. Points marked *unconfirmed* come from the summarized part and need checking.

## What Venice is

A privacy-focused inference service with an OpenAI-compatible API. Text, image, audio, video and embedding models live behind one account. Venice adds its own options (web search, characters, its own system prompt, end-to-end encryption) in a `venice_parameters` object.

## Endpoints

- Base URL: `https://api.venice.ai/api/v1`.
- `POST /chat/completions`: chat, tools, structured output and streaming.
- `GET /models`: the catalog. Without `?type=` it returns text models only. `type` is one of `text`, `image`, `embedding`, `tts`, `asr`, `video`, `music`, `upscale`, `inpaint`, `decision`, `code` or `all`.
- `GET /models/traits`: maps roles, such as a default model, to model IDs. The docs advise reading IDs at runtime instead of hard-coding them.
- `GET /api_keys/rate_limits`: per-model limits (requests per minute, tokens per minute, requests per day).

## Authentication

- `Authorization: Bearer <API key>`.
- An alternative wallet sign-in (`SIGN-IN-WITH-X`, x402 payments) exists. Without credentials the API answers 402 with `x402Version` and `accepts` in the body, not 401. An invalid key answers 401.

## Chat Completions request

- Required: `model` and `messages` (at least one). The schema sets `additionalProperties: false`, so **unknown fields are rejected**: OpenRouter-only fields such as `provider` or `models` must never be sent.
- Sampling: `temperature` (0 to 2), `top_p`, `top_k`, `min_p`, `repetition_penalty`, `frequency_penalty` and `presence_penalty` (-2 to 2), `seed`, `stop`, `n`, `logprobs`, `top_logprobs`.
- Output length: `max_completion_tokens`. `max_tokens` is deprecated.
- Reasoning: a `reasoning` object with `effort` (`none`, `minimal`, `low`, `medium`, `high`, `xhigh`, `max`), `enabled` and `summary`. A top-level `reasoning_effort` takes precedence.
- Structured output: `response_format` of `{"type": "json_schema", "json_schema": {...}}`. `json_object` is deprecated.
- Tools: `{"type": "function", "function": {name, description, parameters, strict}}`, plus the built-in `{"type": "web_search"}` and `{"type": "x_search"}`. Also `tool_choice` and `parallel_tool_calls`.
- Caching: `prompt_cache_key`, `prompt_cache_retention`, and `cache_control` on content parts.
- `user` is accepted and discarded.
- Content parts: `text`, `image_url` (an https URL or a `data:` URL, with `detail` of `auto`, `low`, `high` or `original`), `input_audio`, `video_url` and `file`. Models without vision answer 400 to image parts.
- Assistant messages may carry `reasoning_content`, `reasoning_details`, `thought_signature` and `extra_content`. These must be **sent back unchanged** in later turns of a tool-calling conversation.

### `venice_parameters`

`character_slug`, `enable_web_search` (`"auto"`, `"off"`, `"on"`), `enable_web_scraping`, `enable_web_citations`, `enable_x_search`, `include_search_results_in_stream`, `return_search_results_as_documents`, `include_venice_system_prompt`, `strip_thinking_response`, `disable_thinking` and `enable_e2ee`. Defaults are *unconfirmed*. The summary gives web search off, the Venice system prompt on, and end-to-end encryption on.

## Chat Completions response

- `id`, `object`, `created`, `model`, `choices[]`, `usage`, `cost` and `venice_parameters` (with `web_search_citations[]`).
- `choices[]`: `index`, `finish_reason` (`stop`, `length`, `tool_calls`, `content_filter`), `message` (`role`, `content`, `reasoning_content`, `tool_calls`), `logprobs`, `stop_reason`.
- `usage`: `prompt_tokens`, `completion_tokens`, `total_tokens`, `prompt_tokens_details` (`cached_tokens`, `cache_creation_input_tokens`), and `completion_tokens_details.reasoning_tokens`.
- `cost`: `{"usd": number, "diem": number}`. Diem is Venice's own credit.
- The `X-Balance-Remaining` header (USD) appears on wallet-authenticated requests only.

## Streaming

`stream: true`, with `stream_options.include_usage` for usage in the stream. These points are *unconfirmed*:

- the SSE framing (data lines and a `[DONE]` terminator);
- the shape of the final usage chunk;
- whether `cost` appears in streamed chunks.

A timeout before the first chunk arrives as an in-band SSE error frame.

## Models catalog (`GET /models`)

Each model has `id`, `owned_by`, `type` and `model_spec`. `model_spec` holds:

- `privacy`;
- `capabilities`: `supportsVision`, `supportsFunctionCalling`, `supportsReasoning`, `supportsResponseSchema`, `supportsWebSearch`, `supportsE2EE`;
- `availableContextTokens`, `maxCompletionTokens`, `pricing` and `deprecation`.

## Errors and limits

- Error bodies vary: `{"error": "<message>"}`, sometimes with `code`, `details` or `issues`, or the OpenAI shape `{"error": {"message", "type", "param", "code"}}`. Branch on the HTTP status and `code`, never on the message text.
- Codes by status:

  | Status | Codes |
  | --- | --- |
  | 400 | `INVALID_REQUEST`, `INVALID_MODEL`, `TOO_MANY_TOKENS` |
  | 401 | `AUTHENTICATION_FAILED`, `PRO_ONLY_MODEL` |
  | 402 | `INSUFFICIENT_BALANCE`, `API_KEY_USD_SPEND_LIMIT_EXCEEDED` |
  | 403 | `API_ACCESS_DISABLED` |
  | 404 | `MODEL_NOT_FOUND`, `CHARACTER_NOT_FOUND` |
  | 422 | `CONTENT_POLICY_VIOLATION` |
  | 429 | `RATE_LIMIT_EXCEEDED`, `MODEL_OVERLOADED` |
  | 500 | `INFERENCE_FAILED` |
  | 503 | `MODEL_AT_CAPACITY`, `MODEL_OFFLINE` |
  | 504 | `REQUEST_TIMEOUT` (the docs advise streaming) |

- Rate-limit headers: `x-ratelimit-limit-requests`, `x-ratelimit-remaining-requests` and `x-ratelimit-reset-requests` (Unix milliseconds), and the same three for tokens. There is no `Retry-After`; wait until the reset time.
- A separate budget of failed requests (50 per 30 seconds) is reported in `x-ratelimit-remaining` and `x-ratelimit-resets` on every keyed response, including 401. Requests for features a model lacks count against it.

## Consequences for Gooey

1. **Reuse the Chat Completions client.** Venice is OpenAI-compatible, so `Gooey.Ai.Venice` reuses the Chat Completions wire layer of the OpenRouter client and adds only what differs. Ai-providers ticket 15 proves that layer on Ollama first.
2. **Send only known fields.** The strict schema rejects unknown fields, so the request writer must leave out every field that another provider's options added.
3. **Venice options are typed.** `VeniceOptions` carries `venice_parameters` as a provider option, the same way `OpenRouterOptions` carries routing. Requests set the defaults explicitly instead of relying on the service, because the defaults are unconfirmed and could change.
4. **Reasoning fields round-trip.** `reasoning_content`, `reasoning_details`, `thought_signature` and `extra_content` stay on the assistant `ChatMessage` as opaque provider data and are sent back unchanged.
5. **Errors map to `AiError`.**
   - 402 maps to `QuotaExceeded`.
   - 422 maps to `ContentBlocked`.
   - 429 maps to `RateLimited` and 503 to `ProviderUnavailable`. Both take `RetryAfter` from `x-ratelimit-reset-requests`.
   - The Retry middleware must not use up the budget of failed requests: it stops early when `x-ratelimit-remaining` is low.
6. **Capabilities come from `model_spec.capabilities`**, so the UI can turn off vision, tools or structured output for models without them.
7. **Cost comes from `cost.usd`** and is shown like OpenRouter's cost. Diem is kept as provider data.
8. **Out of scope for now:** wallet (x402) sign-in, Venice characters as a first-class concept, end-to-end encryption, and the image, audio and video endpoints.
