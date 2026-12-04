# 01: Run model and run source tracer

Status: ready-for-agent
Type: task
Blocked by: components Wave 1, and core-framework 03 (Signal writes from any thread) and 10 (window)

**What to build:** an app reports its Agents' work through `IAgentRunSource`, and Gooey holds it as Agent Runs and Spans that views can read.

- [ ] Agent Runs with an ID, a parent, an Agent, a state (queued, running, waiting with a reason, paused, succeeded, failed, cancelled), start and end times, tokens and cost; tokens, cost and duration roll up to ancestors.
- [ ] Spans for model calls, tool calls, handoffs, waits and custom kinds; Span kinds come from an open registry with a name, an icon, a color Token and Automation text.
- [ ] `IAgentRunSource` is a public Strategy that pushes events from any thread into a channel; Gooey applies them in one batch per frame.
- [ ] The source declares capability flags (pause, resume, stop, retry, fork, concurrency).
- [ ] History is windowed: old Spans are paged in on demand, like the Chat List's Message Source.
- [ ] Struct-of-arrays storage; applying an event allocates nothing after warm-up.
- [ ] A fake run source in tests plays scripted streams, including bursts, out-of-order end events and failures mid-way.
