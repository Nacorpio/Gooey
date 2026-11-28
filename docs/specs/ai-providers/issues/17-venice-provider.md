# 17: Venice.ai provider

Status: ready-for-agent
Type: task
Blocked by: 03, 04, 07, 15

**What to build:** an app completes and streams chat replies through Venice.ai by reusing the Chat Completions client. Replies support tools, structured output, cost and Venice's own options. See `docs/research/venice-api.md`.

- [ ] A `Gooey.Ai.Venice` package registers a Venice provider at `https://api.venice.ai/api/v1`, with Bearer authentication from an `ICredentialSource`.
- [ ] Requests send only fields that Venice accepts. Venice's strict schema rejects unknown fields, so no other provider's options may leak in.
- [ ] `VeniceOptions` carries `venice_parameters` as a typed provider option, with defaults set explicitly: web search, citations, the Venice system prompt, the thinking options and the character.
- [ ] `reasoning_content`, `reasoning_details`, `thought_signature` and `extra_content` survive a tool-calling conversation unchanged.
- [ ] `usage` and `cost.usd` fill `AiUsage`. Web search citations are exposed as provider data.
- [ ] Errors map to `AiError`:
  - 402 maps to `QuotaExceeded`.
  - 422 maps to `ContentBlocked`.
  - 429 and 503 take `RetryAfter` from `x-ratelimit-reset-requests`.
  - Retries stop early when the budget of failed requests (`x-ratelimit-remaining`) is low.
- [ ] The model catalog comes from `GET /models`, with capability flags from `model_spec.capabilities`.
- [ ] Tests run against recorded responses and streams.
- [ ] The unconfirmed points in the research notes are checked once against the live API, and the results are recorded in this file:
  - the SSE framing;
  - the final usage chunk;
  - whether `cost` appears in streams;
  - the defaults of `venice_parameters`.
