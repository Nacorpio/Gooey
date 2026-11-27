---
status: proposed
---

# Observability on standard .NET primitives, free when unused

Gooey reports what it does through the standard .NET diagnostics APIs, so `dotnet-counters`, `dotnet-trace` and OpenTelemetry work without Gooey-specific setup: `System.Diagnostics.Metrics` for counters and histograms, `ActivitySource` for traces of rare operations (startup, navigation, Command invocations, Agent sessions), and `ILogger` for logs. Per-frame data is the exception: an `Activity` per frame phase would allocate on every frame and break ADR-0005, so per-frame data goes into the Frame Timeline, a preallocated ring buffer that costs one branch per phase when nothing listens. A single tracing API for everything was rejected: it would be either too slow for frames or too limited for rare events.

## What is observed

- **Frames**: time per phase (input, update, Animations, layout, render recording, GPU, present), missed frames, input-to-photon latency, allocations and garbage collections per frame.
- **Elements**: the Element tree, resolved Styles per Part, layout bounds, and the Invalidation Cause of every redraw.
- **Input**: the route of each Input Event through Interceptors and Behaviors, and which one handled it.
- **Animations**: active Animations, their Timelines and the Animation Clock.
- **Agents**: the audit trail of ADR-0008.
- **Resources**: text shaping cache hit rate, glyph atlas use, GPU memory, texture uploads.

## Consequences

- **Flight Recorder.** The last few seconds of the Frame Timeline are always kept, so a missed frame can be dumped together with what led up to it.
- **Invalidation Causes are recorded when they happen** (Element and reason), because they cannot be reconstructed afterwards.
- **Privacy by default.** Telemetry never contains message text, field values or Command arguments unless the app opts in, and redaction runs before export.
- **The Inspector runs out of process** and connects over a local diagnostics channel, so an app pays nothing while no Inspector is connected.
- **Agents can read diagnostics** through the opt-in MCP server of ADR-0010, within the same permission boundary.
- **NativeAOT** needs `EventSource` support enabled at publish time for EventPipe-based tools; the exact limits on .NET 11 still need to be verified.
- **Performance measurement** builds on the Frame Timeline; see ADR-0012.
