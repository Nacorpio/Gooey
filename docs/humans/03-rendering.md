# 03 Rendering

Gooey draws with its own small GPU renderer instead of Skia (ADR-0002, accepted after two measurements; see below). The renderer is built for what UI actually draws: many rectangles, rounded rectangles and glyphs.

## From Elements to pixels

The diagram shows the full design, carried over from the Chat List spike. The first milestone (M1) builds the rectangle half of it; the next section shows what runs today.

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

In the full design each quad is a 48-byte instance: position, size, texture coordinates, color, kind and corner radius. The GPU expands every instance into a rectangle, and the pixel shader decides whether it is a rounded rectangle (a signed distance field gives smooth corners at any size) or a glyph (coverage from the atlas).

## What M1 draws today

M1 draws Boxes: filled rectangles with rounded corners. `Window.AddBox` stores each Box as a row in struct-of-arrays Element storage (ADR-0003), and returns a `Box` handle that changes its bounds, fill or corner radius. Every change invalidates the window, which presents one frame.

```mermaid
flowchart LR
    App["window.AddBox(bounds, fill, radius)"] --> Store["Element store<br/>Rect[], Color[], float[]"]
    Store --> Build["UI thread writes the draw list<br/>into one of three reused Quad[] buffers"]
    Build --> Packet["FramePacket<br/>clear color + Quads"]
    Packet --> RT["Render thread:<br/>clear, copy quads into the<br/>slot's mapped upload buffer"]
    RT --> Draw["One instanced draw call<br/>4 vertices x N quads"]
    Draw --> PS["Pixel shader:<br/>SDF rounded rectangle,<br/>straight alpha in gamma sRGB"]
    PS --> Present["Present"]
```

```csharp
var platform = new Win32Platform();
using var window = new Window(platform, new Direct3D12Backend(), new WindowOptions("Hello", new PixelSize(640, 400)));
var box = window.AddBox(new Rect(80, 80, 320, 180), new Color(0.96f, 0.62f, 0.2f), cornerRadius: 24);
box.Fill = new Color(0.2f, 0.7f, 0.4f); // presents one frame
platform.Run();
```

- A quad is 36 bytes: bounds, color and corner radius. Glyph quads arrive with text (core-framework ticket 13).
- The three draw list buffers let the UI thread build a frame while the render thread draws another and a third waits, so no thread writes into a buffer another one reads, and a steady frame allocates nothing.
- Each swap chain buffer has its own upload buffer, mapped once and grown only when the draw list outgrows it.
- Colors blend with straight alpha in gamma sRGB (ADR-0027). The shaders compile at runtime when the render thread creates its surface.

## How fast a window opens

ADR-0012 gives a NativeAOT app 150 ms from process start to its first presented frame. The NativeAOT smoke app (`samples/Gooey.Smoke`) opens a window with a Box and prints that time; `eng/Measure-ColdStart.ps1` runs it 11 times, takes the median and compares it with the baseline of the runner type in `eng/performance-baselines.json`. CI runs it on every change and fails when the median exceeds the baseline by more than the tolerance.

```mermaid
flowchart LR
    Start["Process created<br/>(the OS records the time)"] --> Main["Main"] --> Window["UI thread: create<br/>the Win32 window"]
    Window --> Show["UI thread: show the window"]
    Window --> Device["Render thread, at the same time:<br/>create the D3D12 device,<br/>queue and swap chain"]
    Device --> Shaders["Compile shaders,<br/>create the pipeline"]
    Shaders --> First["First Present returns<br/>FrameRecord.PresentedTimestamp"]
```

The first frame's `FrameRecord.PresentedTimestamp` and the time the operating system recorded for the process start give the cold start without guessing when the frame was shown. On the reference machine, creating the hardware Direct3D 12 device takes most of the time today, about 300 ms; the baseline file records the latest numbers.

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
