# 20: Redraw only damaged regions

Status: resolved
Type: task
Blocked by: 15

**What to build:** when something changes, the window redraws only the part of the screen that changed, and keeps the rest. A dense window with one changing Element costs about as much as that Element.

- [x] Changing, adding, removing or reordering an Element damages the regions it covered before and covers after.
- [x] The frame packet carries the damage regions, and both Direct3D 12 surfaces and the recording backend honor them.
- [x] A frame drawn with damage tracking is pixel-identical on WARP to a full redraw of the same Elements, including overlapping, translucent and antialiased edges.
- [x] A resize, a background change or a lost surface redraws everything.
- [x] Many scattered changes are merged, or fall back to a full redraw when that is cheaper.
- [x] Each Invalidation Cause names the Element it concerns as well as the reason (ADR-0011).
- [x] Tests assert exactly on damage regions through the recording backend.
- [x] Frames allocate 0 bytes on both threads.
- [x] The guides on rendering and the frame loop in `docs/humans/` describe damage tracking.

## Comments

- API: `FramePacket.Damage` (`ReadOnlyMemory<PixelRect>`, regions within the packet size that do not overlap; one region of the whole size for a full redraw; none when nothing visible changed). New in `Gooey`: `PixelRect`, `Window.DamageStrategy`, `Window.Id`, public `ElementId`, `Element.Id`/`Box.Id`/`Text.Id`, `MoveToFront()` on `Element`, `Box` and `Text`, `InvalidationCause.WindowId` and `InvalidationCause.Element`, and the `InvalidationReason` members `ElementAdded`, `ElementChanged`, `ElementRemoved`, `ElementMoved`, `BackgroundChanged`, `WindowResized` and `Requested`. New in `Gooey.Rendering`: `IDamageStrategy`, `MergingDamageStrategy`, `DamageRegions`, `DamageHistory`, `Quad.Coverage` and `GlyphRun.Bounds`. `IFontSystem.Shape` gained `out Rect ink`.
- `MoveToFront` is the only reordering operation, added so reordering could be tested. A later move to another position (ticket 19) relinks the Element and calls the store's `MarkSubtreeDamaged`, then records `ElementMoved`.
- `Window.Invalidate()` now means "redraw everything", because the window cannot know what an app changed outside it. Tracked changes go through `Window.Changed(id, reason)` and never call it.
- A Signal write cause has `WindowId` 0: no Element is known when the write happens. The Element causes that follow name what it changed. A removed subtree records one cause, for its top Element.
- Surfaces: the swap chain changed from flip discard to flip sequential and presents with `Present1` dirty rectangles. "Lost surface" is covered by the rule that new or recreated buffers are redrawn whole; Gooey still has no recovery from a removed device, which ends the render thread as before.
- The UI thread still writes the complete draw list, and the render thread still scans it to cull by region; only uploads, glyph preparation, GPU work and presentation follow the Damage.
- Verified outside the test suite, with a throwaway app: on a real window, after 60 partial presents and a resize, the captured pixels matched a full redraw on the hardware adapter and on WARP. NativeAOT cold start showed no difference from the base commit (medians of 11 alternating runs on a busy machine: 558 ms base, 549 ms new).
