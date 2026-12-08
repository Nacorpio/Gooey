# 48: Hover and pressed state from a Behavior

Status: resolved
Type: task
Blocked by: 47

**What to build:** a Component reacts to the pointer: hovering and pressing change how its Parts look through the Part Styles of ticket 40, with no per-frame code.

- [x] A built-in Behavior sets Hover when the pointer is over an Element and Pressed while a button is down on it, and clears them when the pointer leaves or the press ends, through the Styler's state.
- [x] Pressing captures the pointer to the Element until release, so the press ends on it even when the pointer left, and the Element is told when capture is lost (window deactivated, input cancelled).
- [x] Touch and pen have no hover; they set Pressed only.
- [x] A Disabled Element does not react, and sets no Hover or Pressed.
- [x] A change of state invalidates the Element with an Invalidation Cause that names the state, and an Element whose state did not change is not invalidated.
- [x] A headless test moves and presses the pointer and checks the quads drawn for idle, hover, pressed and disabled.
- [x] Reacting to moves allocates nothing; moving the pointer over 5,000 Elements stays within the frame budget.

## Comments

- **Public API:** `PointerStateBehavior(PartStyler)` in `Gooey.Input`. `Behavior` gets the virtual `OnPointerEnter` and `OnPointerExit` (the overridable enter and leave seam, mouse only). `InputContext.CapturePointer()`, `Window.CapturedElement` and `Window.CancelPointerCapture()` (a platform calls it when the window is deactivated) are the capture seam. `InvalidationReason.InteractionStateChanged` names the cause. `PartStyler` records it when its state changes.
- **Layout of the work:** `Window.Pointer.cs` holds hover tracking (two reused buffers of `ElementId`, swapped; the common prefix of the old and new route is kept) and capture. `Window.OnInput` calls them in three lines. Enter and exit are not Input Events, so existing Behaviors and Interceptors see no new events.
- **Capture rules:** the first Element to capture a pointer keeps it until the last button is released or `Cancel`; touch and pen capture by pointer ID. A held mouse hovers only inside its holder, and hover is found again once the hold ends.
- **Allocation:** 3,000 moves over 5,000 Elements that each have the Behavior allocate 0 bytes and take under 4 ms each (`PointerStateTests`).
- **Not done here:** the platform does not call `CancelPointerCapture` on deactivation yet, because the window has no activation event until the keyboard and focus ticket (50) adds one.
