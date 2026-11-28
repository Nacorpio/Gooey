# Measure the renderer with paced frames to decide ADR-0002

Status: needs-triage
Type: prototype
Blocked by: 01

The Chat List spike (issue 01) accepted ADR-0003 but could not decide ADR-0002: Gooey's renderer did 2 to 5 times less work per frame at p99 and allocated nothing, yet end-to-end p99 frame time was dominated by presentation for both variants, because frames were uncapped and `Present(1, 0)` did not cap them on the test machine.

## Task

Extend `prototypes/chat-list-spike/` (both variants, identical measurement code):

- Present through a waitable swap chain with maximum frame latency 1 (ADR-0007), and wait on it before each frame.
- Cap frames at the display's refresh rate even when the driver overrides vsync.
- Add GPU timestamp queries, so GPU time per frame is reported beside render work.
- Count missed frames: frames whose presentation took longer than one refresh interval.
- Run on one monitor only, with no other monitor at a different refresh rate if possible, sparse and dense, 3,000 and 20,000 px/s, 3 runs each.
- Bring A's glyph quality to Skia's level for the comparison: subpixel positioning and gamma-correct blending at minimum.

## Done when

- Results are recorded under `## Answer` here, with the same hardware and software notes as issue 01.
- ADR-0002 is accepted if A misses clearly fewer frames than B in the dense Scenario at equal or better text quality; otherwise ADR-0002 is revised.
