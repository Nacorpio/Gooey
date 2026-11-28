# 02: Ask one noul question end to end

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** a developer sends one state and one noul (yes or no) question to System One and gets a probability back, through the provider interfaces of `docs/specs/ai-providers/spec.md`. This ticket also creates the smallest part of `Gooey.Ai` that System One needs, since the provider layer has no tickets yet: the base provider interface, the decision provider interface, a decision request and response that support noul questions, and the normalized error type. Later tickets and the OpenRouter client widen these types rather than guessing them up front.

- [ ] `Gooey.Ai` contains the base provider and decision provider interfaces, a noul-only decision request and response, and the normalized error type, with no network code.
- [ ] `Gooey.Ai.SystemOne` contains a client that implements the decision provider, sending the request to System One with Bearer authentication.
- [ ] The key comes from a credential source; this ticket provides the environment-variable source for development (`TYPESAFE_API_KEY`).
- [ ] All JSON uses `System.Text.Json` source generation, with no reflection.
- [ ] Tests run against a fake HTTP handler with recorded request and response bodies, so they need no network or key.
- [ ] A NativeAOT smoke app publishes without trim or AOT warnings and asks one noul question when a key is present.
