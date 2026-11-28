# 01: Path rendering probe

Status: ready-for-agent
Type: research
Blocked by: core-framework M1 (first window: renderer, WARP and recording backends)

**What to build:** a spike that chooses how Gooey's renderer draws paths, by measurement against fixed targets, and an ADR that records the choice.

- [ ] Three approaches are spiked behind the GPU interface: (a) CPU coverage rasterization into an atlas at the exact device scale, cached like glyphs; (b) GPU analytic coverage over tiled path segments; (c) tessellation with MSAA. A combination, such as (a) for static and (b) for animated paths, may be measured too.
- [ ] **Static target**: 2,000 icons of 24 px on screen at 0 bytes per frame, with GPU time no more than 1.5 times that of the same icons drawn as glyphs.
- [ ] **Animated target**: 200 changing paths at 60 fps, within 1 ms of GPU time and 0.5 ms of CPU time per frame.
- [ ] **Quality target**: on the resvg path and stroke subset, per-pixel error against the reference PNGs no worse than Skia's; after a DPI change, the next frame is sharp.
- [ ] Measured on the reference machine with paced frames, as in `docs/specs/architecture-spikes/issues/04-paced-frame-renderer-measurement.md`.
- [ ] An approach that misses any target is dropped, even if it wins on others.
- [ ] ADR-0025, "Path rendering", records the numbers and the choice; the spike code goes under `docs/specs/architecture-spikes/`.
- [ ] Tickets 03 to 07 are checked against the chosen approach and adjusted if needed.
