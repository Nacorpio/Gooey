# 04: Errors, retries and cancellation

Status: ready-for-agent
Type: task
Blocked by: 01, 02, and ai-providers 07 (error mapping and Retry)

**What to build:** System One failures reach the app as the normalized error kinds of the provider layer, rate limits are retried the way the service asks, and every call can be cancelled. An app handles a System One failure exactly as it would handle one from any other provider. Retrying comes from the shared Retry decorator of ai-providers 07, not from code of its own.

- [ ] 400 and 422 map to an invalid-request error that keeps the validation details; 401 and 403 map to an authentication error; 429 maps to a rate-limited error with its retry time; network failures and timeouts map to their own kinds.
- [ ] Wrapped in the Retry decorator of ai-providers 07, rate-limited requests are retried after the time given by `retry-after`, up to a configurable limit.
- [ ] Cancellation stops the request and any pending retry and surfaces as a cancelled error.
- [ ] Keys never appear in logs, exceptions or error messages.
- [ ] Error mapping follows the limits and error bodies recorded in ticket 01.
- [ ] Tests cover each status code, a retry that succeeds, a retry limit reached, and cancellation during a retry wait.
