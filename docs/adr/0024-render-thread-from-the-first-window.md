---
status: accepted
---

# A separate render thread from the first window

Each window has a UI thread and a render thread from the first milestone of the core (`docs/specs/core-framework/spec.md`). The UI thread handles input, updates, Signals and layout, then hands an immutable frame packet to the render thread, which records GPU commands and presents. ADR-0009 already needs a render thread for transform, opacity and clip Animations, and ADR-0007, ADR-0017 and ADR-0008 all assume a frame boundary at which work from other threads is applied. Drawing that boundary while the core is one rectangle and one line of text costs little; moving rendering off the UI thread after layout, input, Animations and automation all assume one thread would touch every system at once.

## Considered Options

- **One thread until Animations need a second**: simpler to start and easier to debug, but the move later is a rewrite of the frame loop with every other system already depending on it.
- **A render thread shared by all windows**: fewer threads, but one slow window would delay presentation in every other window.

## Consequences

- The frame packet is the only data the render thread reads. It is built without allocations from preallocated buffers (ADR-0005), and the UI thread never touches GPU objects.
- Tests and the recording backend read the same frame packet, so what is tested is what the render thread draws.
- Frame Timeline phases (ADR-0011) are recorded on both threads, so a missed frame shows which thread was late.
