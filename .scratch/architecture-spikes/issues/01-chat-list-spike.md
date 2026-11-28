# Measure the Chat List spike for ADR-0002 and ADR-0003

Status: resolved
Type: prototype

ADR-0002 (own GPU renderer) and ADR-0003 (data-oriented Element storage) are the two largest bets in Gooey's design, and they stay `proposed` until a measurement supports them. This spike measures both on the Scenario that matters most: a long Chat List.

## Task

Build the same Scenario twice, in throwaway projects outside the main code:

- **(A) Gooey's design**: Element data as structs in arrays addressed by ID (ADR-0003), drawn by a minimal Direct3D 12 renderer with instanced quads and a glyph atlas (ADR-0002, ADR-0016).
- **(B) Baseline**: one heap object per Element, drawn with SkiaSharp.

Both show a Chat List of 100,000 messages of varying height (one to ten lines of text), virtualized, in a window on the development machine. Scroll it programmatically at a fixed speed for at least 30 seconds and measure, per frame:

- frame time (p50, p95, p99);
- bytes allocated (`GC.GetAllocatedBytesForCurrentThread`) and garbage collection counts;
- startup time to the first frame.

Text shaping may use HarfBuzzSharp in both variants (ADR-0020), so that only storage and rendering differ.

## Done when

- The results for both variants are recorded under `## Answer` in this file, with the hardware, the SDK version, and the code changes that were needed to get each variant to its best result.
- The answer applies the decision rule from ADR-0002 and ADR-0003: accept both if (A) has a clearly better p99 frame time and allocates 0 bytes per frame; if (A) only wins on allocations, accept ADR-0003 and reconsider ADR-0002.
- The status of ADR-0002 and ADR-0003 is updated to match.

## Answer

Measured on 2026-11-28. The prototype is in `prototypes/chat-list-spike/` on branch `claude/chat-list-spike-3432e1`; every raw report is in `prototypes/chat-list-spike/results/`, and `run-spike.sh` reproduces a set.

**Verdict: accept ADR-0003. Mark ADR-0002 for reconsideration**, because end-to-end p99 frame time is not clearly better, even though Gooey's renderer does 2 to 5 times less work per frame at p99 and allocates nothing. On this machine, presentation (Present and DWM) dominates the p99 frame time of both variants, so the decision rule's frame-time condition is not met. It is not contradicted either; the follow-up below can settle it.

### Setup

- **Hardware**: Intel Core i5-7400 (4 cores, 4 threads, 3.0 GHz), NVIDIA GeForce GTX 1060 6 GB (driver 32.0.15.8228), 16 GB RAM, Windows 10 Home 19045. Two 1920 × 1080 monitors: DISPLAY1 at 144 Hz (primary), DISPLAY2 at 60 Hz.
- **Software**: .NET SDK 11.0.100-rc.1.26425.128 (runtime 11.0.0-rc.1, a release candidate), both variants published with NativeAOT in Release, HarfBuzzSharp 15.0.0 (loaded from the app folder, version-checked), TerraFX.Interop.Windows 10.0.28000, SkiaSharp 4.158.0.
- **Scenario**: 100,000 messages of 1 to 10 lines (about 550,000 lines in total), generated deterministically, virtualized, scrolled programmatically at 3,000 and 20,000 px/s; 2 s warm-up, then 30 s measured; 3 runs per set, alternating A and B.
  - **Sparse**: a 900 × 1000 window with one column at 15 px Segoe UI (about 10 messages and 1,600 quads per frame).
  - **Dense**: an 1880 × 1000 window with four columns at 11 px (about 55 messages and 9,400 quads per frame), added because Gooey's performance exists to show more information at once.
- **What is identical in both variants**: the Win32 window, the Direct3D 12 device, queue and flip-model swap chain (3 buffers, tearing presents, so frames are not capped), the HarfBuzz shaper, the message data, the scroll driver and the measurement code (`Common/`). Skia runs on its **Direct3D 12 backend** on the same device and queue, so only storage and rendering differ. Both produce the same image (checked by capturing the back buffer).
- **Measured per frame**: frame time (start to start), **render work** (time in the variant's own code: storage walk, shaping of newly visible messages, draw recording and submit, without Present or GPU waits), bytes allocated on the UI thread (`GC.GetAllocatedBytesForCurrentThread`), and GC counts.

### Results

Medians of 3 runs. Frame times include Present.

**Sparse, on DISPLAY1 (144 Hz), machine left alone** (`2-sparse.txt`)

| | A: structs + own D3D12 | B: objects + SkiaSharp |
| --- | --- | --- |
| Render work p50 / p99, 3,000 px/s | 0.10 / 0.44 ms | 0.21 / 1.00 ms |
| Render work p50 / p99, 20,000 px/s | 0.10 / 0.30 ms | 0.24 / 2.24 ms |
| Frame time p50 / p99, 3,000 px/s | 0.25 / 1.31 ms | 0.38 / 1.67 ms |
| Frame time p50 / p99, 20,000 px/s | 0.25 / 0.83 ms | 0.43 / 5.09 ms |
| Bytes allocated per frame | **0** | 7.7 (3,000 px/s), 74 to 98 (20,000 px/s); up to 7 KB in one frame |
| GC collections in 30 s | 0 | gen0 1, gen1 0 to 1 |

**Dense, on DISPLAY1 (144 Hz)** (`3-dense.txt`)

| | A | B |
| --- | --- | --- |
| Render work p50 / p99, 3,000 px/s | 0.23 / 0.53 ms | 0.49 / 1.01 ms |
| Render work p50 / p99, 20,000 px/s | 0.24 / 0.52 ms | 0.54 / 1.29 ms |
| Frame time p99, 3,000 / 20,000 px/s | 2.94 / 7.54 ms (runs ranged 0.85 to 8.97) | 1.36 / 1.79 ms (one run at 22.6) |
| Bytes allocated per frame | **0** | 70 (3,000 px/s), 516 to 863 (20,000 px/s); up to 36 KB in one frame |
| GC collections in 30 s | 0 | gen0 1 to 6, gen1 1 to 2 |

**Sparse and dense, windows opened on DISPLAY2 (60 Hz) so nothing was moved during a run** (`5-sparse-display2.txt`, `6-dense-display2.txt`)

| | A | B |
| --- | --- | --- |
| Sparse render work p99, 3,000 / 20,000 px/s | 0.33 / 0.38 ms | 1.12 / 0.71 ms |
| Dense render work p99, 3,000 / 20,000 px/s | 1.24 / 0.62 ms | 5.78 / 2.14 ms |
| Sparse frame time p99, 3,000 / 20,000 px/s | 7.72 / 7.74 ms | 8.05 / 8.43 ms |
| Dense frame time p99, 3,000 / 20,000 px/s | 9.03 / 8.76 ms | 15.17 / 7.95 ms |
| Bytes allocated per frame | **0** | 10 to 83 sparse, 118 to 1,223 dense |

**Startup and memory**

| | A | B |
| --- | --- | --- |
| Process start to first presented frame | 480 to 560 ms (typical 500 ms) | 680 to 850 ms (typical 720 ms; outliers to 2 s) |
| GC heap / working set after the run | 65 to 67 MiB / 139 to 145 MiB | 92 to 95 MiB / 213 to 220 MiB |

### What the numbers say

1. **Storage (ADR-0003) clearly wins.** A allocates 0 bytes in every frame of every run and never collects. B allocates whenever messages scroll into view (text blobs and their wrappers), up to 36 KB in one frame, with up to 6 gen0 and 2 gen1 collections in 30 seconds. A also uses about 30 % less GC heap and 35 % less working set, and starts about 200 ms sooner, partly because it builds 100,000 messages into arrays instead of about 650,000 objects.
2. **The renderer (ADR-0002) does clearly less work.** A's render work is about half of B's at p50 and 2 to 5 times lower at p99. The gap grows with scroll speed and density, which is where Gooey wants to compete.
3. **End-to-end frame time is dominated by presentation, not by either design.** On DISPLAY2 (60 Hz), both variants hit the same p99 floor of about 8 ms in sparse runs, although their work p99 is 0.3 to 1.1 ms. On DISPLAY1, uncapped at 1,400 to 3,500 fps, A's dense frame-time p99 varied from 0.85 to 9 ms between runs while its work p99 stayed near 0.5 ms. A runs at higher frame rates than B, which floods the DWM present queue more. These measurements cannot show which design has the better p99 frame time when frames are paced.
4. **Two measurement problems surfaced.** `Present(1, 0)` did not cap the frame rate on this machine, likely a driver vsync override (`4-dense-vsync-ineffective.txt`). The first runs were disturbed by moving windows between the 144 Hz and 60 Hz monitors: dragging a window blocks the message loop, and mixed refresh rates disturb DWM pacing (`1-sparse-first-noisy.txt`). Later sets opened the windows in place.
5. **Neither variant meets the startup budget** of ADR-0012 (150 ms). A spends its startup on generating the data, compiling HLSL at runtime and GDI glyph setup; precompiled shaders and lazy data loading are the obvious first steps.
6. **Text quality is not yet equal.** A rasterizes glyphs with GDI in grayscale at whole-pixel positions. Skia has subpixel positioning available and its own gamma handling. Both looked equivalent at 15 px and 11 px in the captures, but ADR-0002 must not count as a win until Gooey's glyph renderer matches Skia's text quality (subpixel positioning, gamma-correct blending, color emoji), per the quality principle in `AGENTS.md`.

### What was tuned

- **A**: shaped glyphs go into a fixed 1M-glyph ring arena (overwritten oldest first) so shaping never allocates; all text lives in one `char[]`; instance data is written into persistently mapped upload buffers, one per back buffer; one instanced draw call per frame; the atlas is uploaded only when a new glyph appears; HarfBuzz is called through `hb_shape` directly to skip the managed wrapper's feature array; the scroll offset is snapped to whole pixels.
- **B**: Skia on Direct3D 12 on the same device and queue (not OpenGL or the CPU rasterizer); one `SKSurface` per back buffer, created once; `SKTextBlobBuilder`, `SKPaint`, `SKFont` and the scratch arrays are reused; text blobs exist only for visible messages and are disposed when they leave; one `Flush` and `Submit` per frame; subpixel text off to match A.
- **Not tried**: caching B's text blobs instead of disposing them (fewer allocations, more memory); a waitable swap chain with frame latency 1 for both.

### Follow-up before deciding ADR-0002

Measure with **paced frames**, which is how Gooey will run (ADR-0007): a waitable swap chain with maximum frame latency 1, a frame cap at the display's refresh rate, GPU timestamp queries for GPU time, on one monitor, and count missed frames against the refresh interval. If A then misses clearly fewer frames than B in the dense Scenario at equal or better text quality, accept ADR-0002. Tracked in `04-paced-frame-renderer-measurement.md`.
