---
status: accepted
---

# Animations are data that the framework advances

An Animation is a description (target value, Spring or easing, delay, Timeline position) that the framework stores and advances itself; user code never runs once per frame to compute an animated value. This keeps the full animation API (Transitions, keyframes, Springs, Timelines, layout animations, enter and exit animations, progress-driven animations) inside the zero-allocation frame budget of ADR-0005, and makes Animations safe to run off the UI thread. A callback-per-frame API was rejected: it is the most flexible, but every callback is an allocation and a missed frame waiting to happen, and it cannot run on the render thread.

## Consequences

- **Interruptible by default.** A new Animation on a value starts from the current value and velocity, so motion never jumps. Springs are first-class for this reason.
- **Typed without boxing.** Animatable value types implement a static abstract interpolation member, so interpolation needs no boxing and no reflection under NativeAOT.
- **Batched.** Active Animations are stored like Element data (ADR-0003) and advanced in one pass per frame.
- **Two threads.** Animations of transform, opacity and clip do not affect layout and run on the render thread, so they stay smooth while the UI thread is busy. Animations that affect layout run on the UI thread.
- **Render Mode.** A running Animation requests the Continuous Render Mode (ADR-0007); the window returns to On Demand when the last one ends.
- **Animation Clock.** Each window has one, which tests, screenshots and debugging tools can pause, slow down or step, and which games tie to their fixed timestep.
- **Reduced motion.** The operating system's reduce-motion setting shortens or skips Animations, except those marked as essential.
- **Theming.** Durations, easings and Spring settings are Motion Tokens, so a Theme changes how the whole app moves.
- **Exit Animations split removal in two.** An Element that is removed leaves the Automation Tree (ADR-0008) and stops receiving input at once, but is still drawn until its exit Animation ends.
- **Escape hatch.** Custom per-frame logic, such as a game view, belongs in an Element that draws its own content and requests Continuous mode, not in the animation system.

Note (2026-11-28): `docs/specs/creative-and-pro-tool-controls/spec.md` adds a public `Curve` type (keyframes with tangents and constant, linear or Bezier interpolation) that keyframe Animations accept as their interpolation, so the Curve Editor edits exactly what the animation system plays.
