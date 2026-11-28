# 03 Rendering

Gooey draws with its own small GPU renderer instead of Skia (ADR-0002, accepted after two measurements; see below). The renderer is built for what UI actually draws: many rectangles, rounded rectangles and glyphs.

## From Elements to pixels

```mermaid
flowchart LR
    Store["Element store<br/>Top[], Height[], ...<br/>(structs in arrays)"] --> Visible["Find visible range<br/>binary search on Top[]"]
    Visible --> Shape{"Shaped text<br/>cached?"}
    Shape -- no --> HB["HarfBuzz shapes the line<br/>into a ring arena"]
    Shape -- yes --> Emit
    HB --> Emit["Write quad instances<br/>bubble: rounded-rect quad<br/>each glyph: atlas quad"]
    Atlas["Glyph atlas<br/>one texture, filled on first use"] --> Emit
    Emit --> Buffer["Persistently mapped<br/>upload buffer"]
    Buffer --> Draw["One instanced draw call<br/>4 vertices x N instances"]
    Draw --> GPU["Pixel shader<br/>SDF for rounded corners,<br/>atlas coverage for glyphs"]
    GPU --> Present["Present"]
```

Each quad is a 48-byte instance: position, size, texture coordinates, color, kind and corner radius. The GPU expands every instance into a rectangle, and the pixel shader decides whether it is a rounded rectangle (a signed distance field gives smooth corners at any size) or a glyph (coverage from the atlas).

## Why this is fast

- **One draw call per frame**, whatever the number of Elements.
- **No allocations**: instances are written straight into GPU-visible memory that is mapped once at startup.
- **Shared glyphs**: every "e" on screen uses the same atlas entry (the Flyweight pattern).
- **Cached shaping**: a line is shaped once and reused while it stays in the ring arena.
- **Damage tracking** (planned): an unchanged frame records nothing.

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

Speed does not excuse worse text. Before the renderer replaces Skia for real, its glyphs must match Skia's quality: subpixel positioning, gamma-correct blending and color emoji. See the design principles in `AGENTS.md`.
