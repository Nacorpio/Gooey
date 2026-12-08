# 46: Pointer events reach an Element

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** the first slice of M4 (Input): a mouse, touch or pen move or press in the window becomes an Input Event and finds the Element under it. Interceptors, Behaviors, states and focus build on this ticket.

- [ ] The platform layer converts pointer messages (move, press, release, leave, cancel) from mouse, touch and pen into Input Events, with position in physical pixels, pointer kind, buttons and modifier keys. Input Events are structs; a `[Union]` struct carries the kinds, not the C# `union` keyword (AGENTS.md).
- [ ] Hit testing finds the topmost Element under a point by walking the bounds arrays in stacking order (ticket 28), and returns none over empty window area. A point on a rounded corner outside the shape is not a hit.
- [ ] Elements can be marked as not hit-testable, so a purely visual Element lets input through to the one below.
- [ ] `Gooey.Testing` can send pointer input to a headless window, and a test checks which Element was hit for points on overlapping, nested and non-hit-testable Elements.
- [ ] Hit testing and event conversion allocate nothing after warm-up (ADR-0005).
- [ ] Public API has XML documentation in the style of `AGENTS.md`, and `docs/humans/04-input.md` shows the real API.
