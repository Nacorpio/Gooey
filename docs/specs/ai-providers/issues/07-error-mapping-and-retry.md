# 07: Error mapping and Retry

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** OpenRouter failures reach the app as the normalized error kinds, and a Retry decorator retries rate limits and transient failures for any chat or decision provider, so every provider in an app fails and recovers the same way.

- [ ] OpenRouter errors (authentication, rate limit, quota, context too long, content blocked, provider unavailable, timeout, invalid request) map to the normalized kinds, keeping the provider's own code and message.
- [ ] Failures during a stream arrive as a failed event, not an exception.
- [ ] A Retry decorator wraps any chat or decision provider and implements the same interface, retrying with exponential backoff and honoring `Retry-After`.
- [ ] Retries stop at a configurable limit, never retry errors that cannot succeed (authentication, invalid request), and stop on cancellation.
- [ ] Tests cover each mapping, a retry that succeeds, the retry limit, and cancellation during a wait.
