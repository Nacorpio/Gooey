---
status: accepted
---

# Frame loop: On Demand by default, Continuous on request

A window draws in the On Demand Render Mode by default: it presents a new frame only when an Element is invalidated, so an idle chat or agentic app uses no GPU time and little battery. A window switches to the Continuous Render Mode while any Element requests it (an animation, a streaming response, a game view), and returns to On Demand when no Element does. Continuous mode runs updates on a fixed timestep, separate from drawing, so game logic is deterministic whatever the display's refresh rate. One loop serves both targets: apps that should sleep and interface-based games that need steady frame pacing.

## Considered Options

- **Always continuous**, as in most game engines: simple, but an idle app burns a CPU core and drains laptop batteries.
- **Always on demand**, as in most UI frameworks: games and long animations have to fake frames with timers, which gives uneven pacing.

## Consequences

- Input is delivered as events in both modes, and can also be polled once per frame in Continuous mode, which games expect.
- Frame pacing uses the platform's waitable swap chain where it exists, to keep input-to-photon latency low.
- Work from other threads (model responses, tool results) is queued and drained once per frame, never applied directly to Elements.
