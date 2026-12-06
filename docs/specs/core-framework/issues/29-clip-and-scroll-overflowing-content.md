# 29: Clip and scroll overflowing content

Status: resolved
Type: task
Blocked by: 28

**What to build:** content that does not fit an Element is clipped, and the app scrolls it by setting an offset, directly or from a Signal. Wheel, drag and keyboard scrolling arrive with input in M4. Sticky positioning arrives here because it needs scrolling.

- [x] An Element clips its subtree to its rectangle, including rounded corners, on Direct3D 12 and on the recording backend.
- [x] A scrolling Element exposes its content size, viewport size and offset, with the offset kept inside the content and usable from a Binding.
- [x] Scrolling does not measure the content again.
- [x] Sticky positioning keeps an Element in view while its section scrolls.
- [x] Layout and scrolling use logical directions, so a right-to-left subtree starts at the other edge.
- [x] A scrolled frame allocates 0 bytes.
- [x] Golden images on WARP cover clipping and sticky positioning.
- [x] The guides in `docs/humans/` show scrolling as built.

## Comments

- New types: `Overflow` (`Visible`, `Clip`, `Scroll`), `ClipRegion` and `Positioning.Sticky`. `Element` and `Box` gained `Overflow`, `ScrollOffset`, `ScrollContentSize` and `ScrollViewportSize`; `Box.BindScrollOffset` is generated. Invalidation Causes: `OverflowChanged` and `ScrollOffsetChanged`.
- The frame packet gained `Clips`. `Quad`, `GlyphRun` and `ImageQuad` gained a last parameter `ClipIndex` (default `0`, no clip), so existing code that builds them compiles unchanged. A `Quad` is now 40 bytes, a glyph instance 52 and an image instance 28. The pixel shaders of the three Direct3D 12 renderers read the clip from one buffer per slot, so a clip costs no extra draw call and the uploads and culling of the renderer are untouched. A frame with no clips draws with pixel shaders that contain no clip code, because a first version that clipped in every pixel shader raised the cold start by 10% and the 99th percentile frame time of the token stream by 23% on WARP; the clipped pixel shaders and pipelines are built when the first frame with a clip is drawn, so that frame costs the render thread a shader compile.
- Scrolling and sticking add to the origins of children when the draw list is written; layout never sees the offset. `WindowPosition` includes scrolling and the sticking of the last frame.
- Simplifications: where clips nest, rectangles intersect and only the corners of the innermost rounded clip apply. An absolute Element whose reference is outside a scroller scrolls with the scroller. The content size is the union of the rectangles of the children, with no end padding. A scrolling Element is laid out like any other, so a flex child that should not shrink needs a shrink factor of `0`; the content is not measured with no limit along the scroll axis, which ADR-0028 had planned.
- Damage: a clipped Element still damages its whole rectangle, even where the clip hides it. Scrolling damages the moved Elements, so a list of many children redraws all of them; virtualization (ticket 30) is what keeps that small.
- Not built: wheel, drag and keyboard scrolling (M4), scrollbars, scroll chaining and snapping, `position: sticky` bottom and end offsets are built but untested in the guides, and sticky inside a scrolling Element that has a scrolling Element between it and its section is not covered.
- Verified: the tests of `ScrollingTests` ran on Linux with fake fonts; the golden images and `ClippingRenderingTests` run on WARP in CI only.
