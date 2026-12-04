# 34: Keep drawing when the Glyph Atlas is full

Status: ready-for-agent
Type: task
Blocked by: 33

**What to build:** a window that shows more distinct glyphs than the Glyph Atlas holds keeps drawing them. Today drawing a new glyph into a full atlas throws.

- [ ] Glyphs that no recent frame used make room for new ones, in coverage and color pages.
- [ ] A single frame that needs more glyphs than the atlas holds still draws all of them.
- [ ] A lost or resized surface still draws correctly after glyphs were evicted.
- [ ] Frames whose glyphs are already in the atlas allocate 0 bytes and upload nothing.
- [ ] A dense Scenario that cycles through many sizes and scripts runs without failure.
- [ ] The guides in `docs/humans/` describe the atlas as built.
