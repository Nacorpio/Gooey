# 02: Image Surface

Status: ready-for-agent
Type: task
Blocked by: viewers-and-canvas 01 (Pan and Zoom)

**What to build:** Pan and Zoom (`docs/specs/viewers-and-canvas/spec.md`) with the Image primitive: a minimal image view that pans and zooms down to single sharp pixels.

- [ ] Pan by drag and wheel; zoom from 10% to 6,400% around the pointer.
- [ ] Nearest-neighbour sampling above 100%, so single pixels stay sharp squares.
- [ ] A pixel grid from 800% up.
- [ ] Zoom in, zoom out, fit and 100% are Commands with keyboard bindings.
- [ ] Panning at 400% zoom allocates nothing per frame after warm-up.
