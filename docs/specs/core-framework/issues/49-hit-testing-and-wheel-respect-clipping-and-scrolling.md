# 49: Hit testing and wheel respect clipping and scrolling

Status: resolved
Type: task
Blocked by: 47

**What to build:** input lands on what the user sees: clipped-away and scrolled-out content takes no input, and the wheel scrolls the nearest scrollable Element, including the virtualized list.

- [x] Hit testing ignores the part of an Element outside the clip of an ancestor, and accounts for scroll offsets (ticket 29) and virtualized items (ticket 30), so only realized items can be hit.
- [x] A wheel or touch pan Input Event scrolls the nearest ancestor with scrolling that can scroll in that direction, and passes to the next one at the end of its range, as in a nested list.
- [x] Wheel scrolling is a Behavior that a built-in scroller adds, so an app can replace it or intercept the event.
- [x] Scrolling moves what is hit in the same frame it is drawn: a test scrolls, then hits a point, and gets the Element that is drawn there.
- [x] Scrolling a virtualized list of 100,000 items by wheel allocates 0 bytes per frame.
- [x] `docs/humans/04-input.md` explains clipping and scrolling in the route.

## Comments

- **Public API:** `WheelInput` (a new case of `InputEvent`, `InputEventKind.Wheel`, with `TryGetValue(out WheelInput)`; position, `DeltaX`/`DeltaY` in physical pixels where positive scrolls toward the end, device, `IsPrecise`, modifiers, timestamp; implements `IInputCase<WheelInput>`), `WheelScrollBehavior` (public, sealed, public constructor), and `FindBehavior<T>()` on `Element` and `Box`. Testing: `SendWheel` on `HeadlessPlatform` and `HeadlessWindow`.
- **Hit testing:** each drawn Element records the clip it was drawn within, and the last draw list's clips are copied into a reused array, so the buffer can go to the render thread. A point must be inside the clip rectangle and its rounded corners. Nothing is allocated once the arrays have grown.
- **Scrolling:** setting `Overflow.Scroll` attaches a `WheelScrollBehavior`, and leaving it detaches one. It scrolls on the bubble phase when the offset can move along an asked axis, and handles the event; otherwise the event bubbles to the next scroller. An app replaces it by removing the Behavior, by adding a Behavior below it that handles the event, or with an Interceptor. Shift turns a vertical distance into a horizontal one, and Ctrl is left to other Behaviors.
- **Windows platform:** `Win32Window` converts `WM_MOUSEWHEEL` and `WM_MOUSEHWHEEL` (system lines per notch, 16 pixels a line at 96 DPI scaled by the window DPI). It builds on Linux but was not run, since it needs Windows. Touch pan is covered by the event (`Device`) and by `SendWheel`, but no platform conversion of touch panning (`WM_GESTURE` or Direct Manipulation) is written yet.
- **Allocation:** 60 wheel events with frames over a 100,000-item virtualized list, with a hit test each, allocate 0 bytes (`WheelScrollingTests`).
- **Not done here:** hover and pressed state after scrolling (48), keyboard scrolling (50), route records (53).
