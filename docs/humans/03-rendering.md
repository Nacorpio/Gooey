# 03 Rendering

Gooey draws with its own small GPU renderer instead of Skia (ADR-0002, accepted after two measurements; see below). The renderer is built for what UI actually draws: many rectangles, rounded rectangles and glyphs.

## From Elements to pixels

```mermaid
flowchart LR
    subgraph UI["UI thread"]
        Store["Element store<br/>Bounds[], Fill[], Content[], ...<br/>(structs in arrays)"] --> Shape{"Text or font<br/>changed?"}
        Shape -- yes --> HB["HarfBuzz shapes<br/>that Text only"]
        Shape -- no --> Emit
        HB --> Emit["Write the draw list:<br/>a quad per Box,<br/>a Glyph Run per Text"]
    end
    Emit --> Packet["Frame packet<br/>quads, Glyph Runs, glyphs"]
    subgraph Render["Render thread"]
        Packet --> Atlas["Glyph Atlas<br/>DirectWrite rasterizes<br/>each glyph once"]
        Atlas --> Buffer["Persistently mapped<br/>upload buffers"]
        Buffer --> Draw["Instanced draw calls<br/>back to front"]
        Draw --> GPU["Pixel shaders<br/>SDF for rounded corners,<br/>atlas coverage for glyphs"]
    end
    GPU --> Present["Present"]
```

The UI thread shapes a Text with HarfBuzz (ADR-0020) only when its text or font changes, and keeps the shaped glyphs with the Element; moving it or changing its color reuses them. Each frame it writes the draw list into one of three reused buffers and hands the frame packet to the render thread (ADR-0024).

A Box is one 36-byte quad: its rectangle, color and corner radius. The pixel shader turns the signed distance to the rounded rectangle into coverage, which gives smooth corners at any size. A glyph is a quad that covers whole pixels and reads its coverage from the Glyph Atlas, where DirectWrite rasterized it once at one of four positions within a pixel. Quads and Glyph Runs are drawn in the order of their Elements, so a run of quads between two Texts is one instanced draw call.

Glyphs blend in linear light: they are drawn through an sRGB view of the render target, so the GPU decodes the pixels below, blends, and encodes the result. Everything else blends in gamma-encoded sRGB, as browsers do (ADR-0027).

## Why this is fast

- **Few draw calls**: one per run of quads and one per Text, whatever the number of glyphs.
- **No allocations**: instances are written straight into GPU-visible memory that stays mapped, and the draw list buffers are reused, so a frame allocates 0 bytes once its text is shaped and its glyphs are in the atlas.
- **Shared glyphs**: every "e" on screen uses the same atlas entry (the Flyweight pattern).
- **Shaping only on change**: changing one Text reshapes that Text and no other.
- **Damage tracking** (planned): an unchanged frame records nothing.

## How fast a window opens

ADR-0012 gives a NativeAOT app 150 ms from process start to its first presented frame. The NativeAOT smoke app (`samples/Gooey.Smoke`) opens a window with a Box and a line of text and prints that time; `eng/Measure-ColdStart.ps1` runs it 11 times, takes the median and compares it with the baseline of the runner type in `eng/performance-baselines.json`. CI runs it on every change. GitHub's machines differ too much for one stored number, so CI also builds the base commit, runs both apps in turn on the same machine and fails when the new one is more than 10 % slower. The stored baseline stays as a wider ceiling, which catches many small slowdowns that add up.

```mermaid
flowchart LR
    change[New commit] --> publishNew[Publish smoke app]
    base[Base commit] --> publishBase[Publish smoke app]
    publishNew --> run[Run both in turn on one machine]
    publishBase --> run
    run --> paired{Slower than base?}
    run --> ceiling{Over the runner's ceiling?}
```

```mermaid
flowchart LR
    Start["Process created<br/>(the OS records the time)"] --> Main["Main"] --> Prepare["new Window:<br/>gpu.Prepare()"]
    Prepare --> UI["UI thread:<br/>create and show the window,<br/>shape the text"]
    Prepare --> Device["Thread pool:<br/>create the D3D12 device<br/>and its queue"]
    Prepare --> Shaders["Thread pool:<br/>compile the shaders<br/>(once per process)"]
    UI --> Surface["Render thread:<br/>take the device, create the<br/>swap chain and pipelines"]
    Device --> Surface
    Shaders --> Surface
    Surface --> First["First Present returns<br/>FrameRecord.PresentedTimestamp"]
```

The first frame's `FrameRecord.PresentedTimestamp` and the time the operating system recorded for the process start give the cold start without guessing when the frame was shown.

Loading the GPU driver is the slowest step, so a new `Window` first calls `IGpuBackend.Prepare`. The Direct3D 12 backend then creates the device and its queue on one thread-pool thread and compiles the shaders on another, while the UI thread creates the window. The render thread takes the prepared device when it creates the surface. A backend that has nothing to prepare keeps the default, which does nothing.

```csharp
// An app that knows it will open a window can start the driver loading even earlier.
var gpu = new Direct3D12Backend();
gpu.Prepare();
```

On the reference machine, creating the hardware device and its queue still takes about 330 ms of the 381 ms, so the 150 ms budget is not met there yet. On WARP, which CI uses, the whole cold start is about 58 ms. CI gates only its own runner type; the reference baseline is measured by hand on an otherwise idle machine, because other busy applications nearly double it. The baseline file records the latest numbers.

WARP runs one frame at a time in the process: two surfaces on WARP that ran their first draw calls at the same time crashed inside `d3d10warp.dll`, so a WARP frame holds a process-wide lock until the GPU has finished it. Hardware adapters do not take the lock.

## What the Chat List spike measured

The spike built the same 100,000-message Chat List twice: (A) Gooey's design with this renderer, and (B) one object per Element drawn by SkiaSharp on Direct3D 12 on the same swap chain. Full results are in `docs/specs/architecture-spikes/issues/01-chat-list-spike.md`.

| Dense screen, 4 columns, about 9,400 quads | A: Gooey design | B: objects + Skia |
| --- | --- | --- |
| Render work per frame, p50 | 0.23 ms | 0.49 to 0.60 ms |
| Render work per frame, p99 | 0.5 to 1.2 ms | 1.0 to 5.8 ms |
| Bytes allocated per frame | 0 | 70 to 1,223 on average, up to 36 KB |
| Garbage collections in 30 s | 0 | up to 6 gen0 and 2 gen1 |

The storage design (ADR-0003) was accepted. A second measurement with frames paced to a 144 Hz display and equal text quality (`docs/specs/architecture-spikes/issues/04-paced-frame-renderer-measurement.md`) accepted the renderer (ADR-0002):

| Dense screen, paced at 144 Hz | A: Gooey design | B: objects + Skia |
| --- | --- | --- |
| Missed frames (pooled, about 25,000 frames each) | 1.3 % | 2.6 % |
| Display refreshes skipped | 670 | 1,649 |
| GPU time per frame, p50 | 0.11 ms | about 1.1 ms |

## Text quality comes first

Speed does not excuse worse text: the renderer's glyphs must match Skia's quality (ADR-0002). Glyphs are placed at quarter-pixel horizontal positions and blended in linear light, and a line of Segoe UI at 16 pixels differs from Skia's rendering of the same glyph positions by 0.33 levels out of 255 on average, with the same number of solid and antialiased pixels (`docs/specs/core-framework/issues/13-draw-one-line-of-text.md`). Color emoji and font fallback are still to do. See the design principles in `AGENTS.md`.
