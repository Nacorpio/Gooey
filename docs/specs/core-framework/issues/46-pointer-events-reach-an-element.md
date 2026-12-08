# 46: Pointer events reach an Element

Status: resolved
Type: task
Blocked by: None (can start immediately)

**What to build:** the first slice of M4 (Input): a mouse, touch or pen move or press in the window becomes an Input Event and finds the Element under it. Interceptors, Behaviors, states and focus build on this ticket.

- [x] The platform layer converts pointer messages (move, press, release, leave, cancel) from mouse, touch and pen into Input Events, with position in physical pixels, pointer kind, buttons and modifier keys. Input Events are structs; a `[Union]` struct carries the kinds, not the C# `union` keyword (AGENTS.md).
- [x] Hit testing finds the topmost Element under a point by walking the bounds arrays in stacking order (ticket 28), and returns none over empty window area. A point on a rounded corner outside the shape is not a hit.
- [x] Elements can be marked as not hit-testable, so a purely visual Element lets input through to the one below.
- [x] `Gooey.Testing` can send pointer input to a headless window, and a test checks which Element was hit for points on overlapping, nested and non-hit-testable Elements.
- [x] Hit testing and event conversion allocate nothing after warm-up (ADR-0005).
- [x] Public API has XML documentation in the style of `AGENTS.md`, and `docs/humans/04-input.md` shows the real API.

## Comments

- **Public API:** namespace `Gooey.Input` with `InputEvent` (`[Union]` struct, `HasValue`, `TryGetValue(out PointerInput)`), `InputEventKind`, `PointerInput`, `PointerEventKind`, `PointerDevice`, `PointerButtons`; `IPlatformWindowEvents.OnInput`; `Window.HitTest`, `Window.PointerTarget`, and `IsHitTestable` on `Element`, `Box` and `Text`. `HeadlessWindow.SendPointer` and `HeadlessPlatform.SendPointer`/`SendInput` drive tests.
- **How hit testing works:** `WriteDrawList` records the order it draws Elements in, as an index and a generation per Element. `HitTest` walks it backwards, so it always agrees with what was drawn, including positioned and z-indexed Elements, and a removed Element is skipped by its generation. It uses the last frame that was drawn, so tests render a frame first.
- **Not done here:** clipping and scroll offsets (ticket 49, the draw order includes clipped-away Elements for now), routing to Interceptors and Behaviors (47), hover and pressed state (48), keyboard (50).
- **Windows:** `Win32Window` turns `WM_POINTER*` messages into reports, and `Win32Platform` calls `EnableMouseInPointer`, so the mouse takes the same path as touch and pen. This code compiles but was not run: this session has no Windows, so a Windows CI run and a manual check on a touch or pen device are still due.
- **Touch and pen detail:** buttons come from `POINTER_FLAG_*BUTTON` and `ButtonChangeType`; a press or release with no change type becomes the primary button.
- **Allocation:** 200 hit tests and 200 pointer reports over 5,000 Elements allocate 0 bytes (`HitTestTests`).
