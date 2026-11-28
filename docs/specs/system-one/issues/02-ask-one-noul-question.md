# 02: Ask one noul question end to end

Status: ready-for-agent
Type: task
Blocked by: ai-providers 01 (Gooey.Ai base and provider registry), which needs core-framework 01

**What to build:** a developer sends one state and one noul (yes or no) question to System One and gets a probability back, through the provider interfaces of `docs/specs/ai-providers/spec.md`. The `Gooey.Ai` base (provider interface, registry, normalized error type, credential sources) comes from ai-providers 01; this ticket widens it with the decision capability only, starting with noul questions.

- [ ] `Gooey.Ai` gains the decision provider interface and a noul-only decision request and response, with no network code.
- [ ] `Gooey.Ai.SystemOne` contains a client that implements the decision provider, sending the request to System One with Bearer authentication.
- [ ] The key comes from the environment-variable credential source of ai-providers 01 (`TYPESAFE_API_KEY`).
- [ ] All JSON uses `System.Text.Json` source generation, with no reflection.
- [ ] Tests run against a fake HTTP handler with recorded request and response bodies, so they need no network or key.
- [ ] A NativeAOT smoke app publishes without trim or AOT warnings and asks one noul question when a key is present.
