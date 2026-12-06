# 29: Clip and scroll overflowing content

Status: ready-for-human
Type: task
Blocked by: 28

**What to build:** content that does not fit an Element is clipped, and the app scrolls it by setting an offset, directly or from a Signal. Wheel, drag and keyboard scrolling arrive with input in M4. Sticky positioning arrives here because it needs scrolling.

- [ ] An Element clips its subtree to its rectangle, including rounded corners, on Direct3D 12 and on the recording backend. (Recording backend done and tested; Direct3D 12 written but never run.)
- [x] A scrolling Element exposes its content size, viewport size and offset, with the offset kept inside the content and usable from a Binding.
- [x] Scrolling does not measure the content again.
- [x] Sticky positioning keeps an Element in view while its section scrolls.
- [x] Layout and scrolling use logical directions, so a right-to-left subtree starts at the other edge.
- [x] A scrolled frame allocates 0 bytes.
- [ ] Golden images on WARP cover clipping and sticky positioning. The tests exist, but their reference PNGs could not be made on the Linux machine this ticket was built on: see the comments.
- [x] The guides in `docs/humans/` show scrolling as built.

## Comments

- New types: `Overflow` (`Visible`, `Clip`, `Scroll`), `ClipRegion` (a rectangle and corner radius, in `Gooey.Rendering`) and `Positioning.Sticky`. `Element` and `Box` gained `Overflow`, `ScrollOffset` (`Box.ScrollOffset` is `[SignalBindable]`, so `BindScrollOffset` exists; `Element.Bind` works too), `ContentSize` and `ViewportSize`. `Quad`, `GlyphRun` and `ImageQuad` gained a trailing `Clip` (a 1-based number into the new `FramePacket.Clips`, `0` for none), so existing code that builds them keeps compiling. Invalidation Causes: `OverflowChanged` and `ScrollOffsetChanged`. The glossary (Overflow, Positioning) and ADR-0028 record them.
- Scrolling is applied while the draw list is written: each Element's window origin adds the scroll translation of its parent, so layout, measuring and arranging are untouched. A test counts the calls of a layout across 20 scrolls and finds none. Damage follows from the origin changing, limited to the clip, so scrolling damages only the scrolling Element.
- The scroll offset is requested and limited when it is used: `ScrollOffset` returns the request limited to the content, and a larger request waits for the content to grow. Content size is the size of the Element or the extent of its children toward the end, from layout's rectangles. It is worked out when asked and for each scrolling Element once per frame, in time proportional to its children.
- Clips: one region for each clipping Element, already the overlap of the clips above it. Corners of an overlap come from the clip that sets the edges, square where both do. This is exact for one rounded clip. Where clips nest, only the corners of one are kept: a child clip inside a rounded parent drops the parent's rounding, so its content may show at the parent's corners. Fixed Elements escape the clips above them; absolute ones do not (CSS lets them escape when their reference is outside the clip).
- Sticky: held against the nearest scrolling ancestor or the window, within its parent (a scrolling parent holds it for the whole content). Where both offsets of an axis are set and it does not fit, top or start wins.
- Not covered: wheel, drag and keyboard scrolling (M4). The root of the window cannot scroll. A frame still writes every Element, clipped away or not, so a very long scrolled list is the job of the virtualized list (ticket 30). Hit testing will need the clip regions.
- **Not verified here.** The ticket was built on a Linux machine with no Windows, Direct3D 12 or DirectWrite. The core, the recording backend and all their tests ran and pass (`ClippingTests`, `ScrollingTests`, `StickyPositioningTests`; 31 tests, which cover clip regions, damage, logical directions, binding, no re-measure and 0 UI-thread bytes per scrolled frame). The Direct3D 12 changes (clip rectangle and radius in every quad, glyph and image instance; `ClipCoverage` in the three pixel shaders; instance sizes 56, 68 and 44 bytes) compile but never ran, and the HLSL was never compiled. `ClippingRenderingTests` holds the WARP tests: pixel assertions worked out by hand, and goldens `clip-rounded.png` and `scroll-sticky.png`, which do not exist yet. Run them on Windows, check the `.actual.png` files in `golden-failures` by eye, and copy them to `tests/Gooey.Tests/Golden`. The existing Windows-only tests were not run either.
