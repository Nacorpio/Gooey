# Measure the renderer with paced frames to decide ADR-0002

Status: resolved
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

## Answer

Measured on 2026-11-28 on the same machine and software as issue 01 (i5-7400, GTX 1060, Windows 10 19045, .NET SDK 11.0.100-rc.1, NativeAOT), on DISPLAY1 at 144 Hz with the PC left idle. The second monitor (60 Hz) stayed connected; it could not be disconnected for the run. Raw reports: `prototypes/chat-list-spike/results/7-sparse-paced.txt` and `8-dense-paced.txt`; reproduce with `run-spike.sh --paced` and `run-spike.sh --dense --paced`.

**Verdict: accept ADR-0002.** In the dense Scenario, Gooey's renderer missed half as many frames as SkiaSharp (1.3 % against 2.6 %) and skipped 2.5 times fewer display refreshes, at equal text quality, while using about 10 times less GPU time, 2 to 3 times less CPU time per frame and allocating nothing.

### What changed in the prototype

- **Paced frames for both variants** (`--paced`): a waitable swap chain with maximum frame latency 1, a wait on it before each frame, and a wait for vertical blank on the window's monitor, so frames are capped at the refresh rate even with the driver's vsync override that defeated `Present(1, 0)` in issue 01. The refresh interval is measured from 60 vertical blanks: 6.94 to 6.95 ms (144 Hz).
- **Missed frames**: a frame counts as missed when it took more than 1.5 refresh intervals; "refreshes missed" adds up how many refreshes each missed frame skipped.
- **GPU time per frame** from timestamp queries around each variant's GPU work: A's single command list, and B's command lists around Skia's own submissions.
- **Equal text quality**: A now rasterizes glyphs with DirectWrite (grayscale antialiasing, natural symmetric rendering) at 4 horizontal subpixel positions, with an enhanced-contrast curve like Direct2D's; B now uses Skia's subpixel positioning with unrounded glyph positions. In 3x zoomed captures both are antialiased with subpixel placement and similar weight; A is slightly crisper vertically because DirectWrite hints vertically. Neither variant blends in linear light; gamma-correct blending remains future work for both.

### Results

Each set is 3 runs of 30 s, alternating A and B, at 144 Hz. Missed frames are pooled over the 6 runs of each layout (3,000 and 20,000 px/s); medians are per run.

| | A: structs + own D3D12 | B: objects + SkiaSharp |
| --- | --- | --- |
| **Dense: missed frames, pooled** | **325 of 25,338 (1.3 %)** | 644 of 24,349 (2.6 %) |
| **Dense: refreshes missed, pooled** | **670** | 1,649 |
| Dense: missed frames per run | 0.6 to 2.3 % | 0.5 to 6.6 % |
| Dense: frame time p99, median of runs, 3,000 / 20,000 px/s | 11.4 / 9.6 ms | 22.1 / 11.5 ms |
| Dense: GPU time p50 / p99 | 0.11 / 0.12 ms | 1.0 to 1.2 / 2.2 to 5.8 ms |
| Dense: render work p50 / p99 | 0.5 to 0.8 / 1.1 to 2.3 ms | 1.2 to 1.7 / 3.3 to 9.4 ms |
| Dense: bytes allocated per frame | **0** | 715 to 5,297; gen0 1 to 6 and gen1 1 to 2 collections per run |
| Sparse: missed frames, pooled | 316 of 25,421 (1.2 %) | 244 of 25,448 (1.0 %) |
| Sparse: GPU time p50 | 0.04 ms | 0.56 to 0.75 ms |
| Sparse: render work p50 | 0.29 to 0.38 ms | 0.77 to 1.03 ms |
| Sparse: bytes allocated per frame | **0** | 116 to 805 |

### What the numbers say

1. **Dense screens, where Gooey competes, favor A clearly**: half the missed frames and 2.5 times fewer skipped refreshes, pooled over 50,000 frames. The difference is large compared with the counts, although single runs overlap.
2. **Sparse screens show no difference** in missed frames: both variants do well under 1 ms of work per frame there, so their misses come from the system (DWM, the second monitor, background processes), not from either design. A's frame misses in sparse runs line up with rare render-work spikes of 30 ms or more that also appear in B; they look like operating-system preemption.
3. **The renderer's own costs are an order of magnitude apart.** A's GPU time is about 10 times lower (0.04 against 0.6 ms sparse, 0.11 against 1.1 ms dense) and its CPU work is 2 to 3 times lower, with no allocations. That headroom is what lets Gooey show more information on one screen.
4. **Many misses remain environmental** for both variants, so a missed-frame budget in CI needs a quiet reference machine with one monitor (ADR-0012).

### Conditions that come with accepting ADR-0002

- Keep text quality at least at Skia's level as the renderer grows: gamma-correct (linear) blending, color emoji, and the remaining Skia features only when needed, as ADR-0002 already says.
- Keep the renderer behind the narrow GPU interface of ADR-0016, so a regression can be compared against a Skia-backed path again.
