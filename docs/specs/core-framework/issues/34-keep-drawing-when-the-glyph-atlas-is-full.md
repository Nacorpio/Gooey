# 34: Keep drawing when the Glyph Atlas is full

Status: resolved
Type: task
Blocked by: 33

**What to build:** a window that shows more distinct glyphs than the Glyph Atlas holds keeps drawing them. Today drawing a new glyph into a full atlas throws.

- [x] Glyphs that no recent frame used make room for new ones, in coverage and color pages.
- [x] A single frame that needs more glyphs than the atlas holds still draws all of them.
- [x] A lost or resized surface still draws correctly after glyphs were evicted.
- [x] Frames whose glyphs are already in the atlas allocate 0 bytes and upload nothing.
- [x] A dense Scenario that cycles through many sizes and scripts runs without failure.
- [x] The guides in `docs/humans/` describe the atlas as built.

## Comments

### Implementer notes

- Pages are divided into rows (shelves). Whole adjacent rows are evicted. Rows that the current pass has drawn from are pinned. `IGlyphEvictionStrategy` chooses the rows and is set with `Direct3D12Backend.GlyphEviction`. The default is `LeastRecentGlyphEvictionStrategy`. Age is counted in draw passes.
- A frame that needs more than the atlas holds is drawn in passes: upload, draw every damaged region back to front up to the glyph that found no room, continue from there. Regions are cleared once, before the first pass.
- In-flight frames: atlas pixels live in CPU memory. Textures change only through `CopyTextureRegion` recorded in the command list, from a staging buffer per frame slot, between shader resource and copy destination states. A replaced staging buffer lives until the slot's next frame begins. Do not write atlas textures from the CPU.
- Every atlas texture rests in the shader resource state, including new ones. The glyph shader selects among all color page views, and GPU-based validation reported pages left in the copy destination state during a draw.
- Statistics are in `IGpuSurface.Glyphs` and `FrameRecord.Glyphs`.
- `GlyphChurnScenario` (`--glyph-churn`, `--hardware` for the GPU) is separate from the token stream Scenario. It requires Segoe UI only. Other scripts come from the Fallback Chain and may draw as missing-glyph boxes on a machine without those fonts.

### Verification (Windows 10, 10.0.19045)

- Release build: 0 warnings. Tests: 516 passed, 0 failed. Style check, Hot Reload trim check and NativeAOT smoke app passed.
- Token stream Scenario: 101424 bytes (unchanged), 0 for ticks without a token.
- Glyph churn on WARP: 64 frames, 160775 pictures rasterized, 159869 evicted, 211178192 bytes uploaded, at most 9 extra passes in a frame.
- Direct3D 12 debug layer and GPU-based validation, run by hand with a temporary logging patch that is not committed: they found the state error described above, which is fixed. Afterwards the only message was the existing `CLEARRENDERTARGETVIEW_MISMATCHINGCLEARVALUE` warning of offscreen targets. A throwaway window with a hardware swap chain running the churn Scenario produced no message, on hardware and on WARP. The last change to how staging room is reserved was made after the debug layer runs; it changes no resource state.

### Honest gaps

- Only the first test was seen failing before its code. Most other tests were written after the implementation.
- "Used" means drawn. A glyph that stays on screen outside the Damage ages, can be evicted and is rasterized again at its next redraw.
- A frame that needs more than the atlas rasterizes much of it again on every redraw, because least recent eviction is the worst case for cyclic use. Frame timings were not judged.
- Rows are evicted whole, so one glyph in constant use keeps its row. There is one coverage page. Color pages are never released.
- A coverage glyph larger than a page (about 2,046 pixels) is not drawn, and nothing reports it.
- Gooey has no recovery from a removed device. "Lost surface" is tested as a new surface; resize is tested on the offscreen surface only. Swap chain pixels were not compared.
- Frames that rasterize or evict allocate on the render thread.
- Each page takes as much CPU memory as video memory. A slot keeps up to 4 MiB of staging memory; more is released after the frame, which waits for the GPU, so sustained heavy churn creates it again every frame.
- The seam covers which rows to evict, not packing or rasterizing.
- No automated test runs the debug layer.
- CI has not run. The fonts of the windows-2025 runner are unverified; the tests need Segoe UI and the committed test emoji font and compare against reference windows drawn on the same machine.
