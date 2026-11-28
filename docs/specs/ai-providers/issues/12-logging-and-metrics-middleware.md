# 12: Logging and metrics middleware

Status: ready-for-agent
Type: task
Blocked by: 02, and core-framework 09 (EventSource under NativeAOT probe)

**What to build:** an app sees request counts, latency, tokens, cost and errors per provider and model in `dotnet-counters`, `dotnet-trace` and OpenTelemetry, without Gooey-specific setup (ADR-0011), and never sees message text there unless it opts in.

- [ ] A decorator records metrics through `System.Diagnostics.Metrics` (requests, latency, time to first token, tokens, cost, errors by kind) and a trace per request through `ActivitySource`.
- [ ] Logs go through `ILogger`.
- [ ] Message text, tool arguments and keys are excluded by default; including text is an explicit opt-in.
- [ ] Publish settings follow the answer of core-framework 09.
- [ ] Tests read the emitted metrics and activities and check that no message text appears by default.
