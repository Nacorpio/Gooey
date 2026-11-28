# 11: Fallback across providers and models

Status: ready-for-agent
Type: task
Blocked by: 07

**What to build:** when a model or provider is unavailable, a request moves to the next model in its list, then to the next provider, so an app keeps working through an outage.

- [ ] A chat request can name an ordered list of models; when one fails with an unavailable or rate-limited error, the next is tried.
- [ ] A Fallback decorator tries another provider when the first is unavailable, and implements the same interface.
- [ ] Errors that a fallback cannot fix, such as an invalid request, are returned at once without trying the rest.
- [ ] The response reports which model and provider answered.
- [ ] Tests cover model fallback, provider fallback, and an error that stops the chain.
