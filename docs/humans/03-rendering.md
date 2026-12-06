# 03 Rendering

Gooey draws with its own small GPU renderer instead of Skia (ADR-0002, accepted after two measurements; see below). The renderer is built for what UI actually draws: many rectangles, rounded rectangles and glyphs.

## From Elements to pixels

```mermaid
flowchart LR
    subgraph UI["UI thread"]
        Store["Element store<br/>Bounds[], Fill[], Content[], Picture[], ...<br/>(structs in arrays)"] --> Shape{"Text or font<br/>changed?"}
        Shape -- yes --> HB["HarfBuzz shapes<br/>what changed of that Text,<br/>with fallback fonts for<br/>characters its font lacks"]
        Shape -- no --> Emit
        HB --> Emit["Write the draw list:<br/>a quad per Box,<br/>a Glyph Run per line<br/>of a Text and font,<br/>an Image quad per Image"]
    end
    Emit --> Packet["Frame packet<br/>quads, Glyph Runs, glyphs,<br/>Image quads, clip regions, Damage"]
    subgraph Render["Render thread"]
        Packet --> Atlas["Glyph Atlas<br/>DirectWrite rasterizes<br/>glyphs it does not hold:<br/>coverage, or a color picture"]
        Atlas --> Buffer["Persistently mapped<br/>upload buffers:<br/>only what reaches the Damage,<br/>new pictures into textures"]
        Buffer --> Draw["Clear and redraw<br/>each damaged region,<br/>back to front"]
        Draw --> GPU["Pixel shaders<br/>SDF for rounded corners,<br/>atlas coverage and color for glyphs,<br/>textures for pictures"]
    end
    GPU --> Present["Present"]
```

The UI thread shapes a Text with HarfBuzz (ADR-0020) only when its text, font or wrapping changes, and keeps the shaped glyphs with the Element; moving it, giving it another width, moving an Element above it or changing its color reuses them. After Layout it breaks each Text into lines at the width it got (below). Each frame it writes the draw list into one of three reused buffers and hands the frame packet to the render thread (ADR-0024).

The Element store keeps each position as the app gave it, measured from the parent (see `02-elements-and-components.md`). Writing the draw list walks parents before children, so it places each Element within the window with one addition, to where its parent is. A frame packet holds only window coordinates, and a backend knows nothing of parents.

A Box is one 40-byte quad: its rectangle, color, corner radius and the number of the clip region it is drawn through. The pixel shader turns the signed distance to the rounded rectangle into coverage, which gives smooth corners at any size. A glyph is a quad that covers whole pixels and reads its coverage from the Glyph Atlas, where DirectWrite rasterized it at one of four positions within a pixel; a Color Glyph reads its picture instead (below). Quads, Glyph Runs and Image quads are drawn in the order of their Elements, so a run of quads between two Texts is one instanced draw call.

Clipping is part of the draw list, not of the draw calls. An Element that clips or scrolls adds a clip region, a rectangle and a corner radius that is already the overlap of the clips above it, and each quad, Glyph Run and Image quad names its region by number. Each GPU instance carries the region it is drawn through, and the pixel shader multiplies the coverage of the quad by the coverage of the clip, both from a signed distance to a rounded rectangle, so a clip needs no extra draw call, no stencil and no change of state, and a rounded clip is antialiased like a Box. Scrolling is not a rendering feature: the UI thread writes the scrolled positions of the children into the draw list, and the render thread sees an ordinary frame. See `02-elements-and-components.md`.

Glyphs blend in linear light: they are drawn through an sRGB view of the render target, so the GPU decodes the pixels below, blends, and encodes the result. Everything else blends in gamma-encoded sRGB, as browsers do (ADR-0027).

## Lines

A Text that wraps is shaped one **unit** at a time: what lies between two places where a line may end, mostly a word and the spaces after it. Lines are then filled with units, which is only adding up widths.

```mermaid
flowchart LR
    Content["Content changed"] --> Prefix["Keep the units of the<br/>unchanged beginning"]
    Prefix --> Shape["Shape the rest,<br/>unit by unit"]
    Shape --> Measure["Layout asks how high<br/>the Text is at a width"]
    Width["Width changed"] --> Measure
    Measure --> Fill["Fill lines with units,<br/>from the first line<br/>that can differ"]
    Fill --> Diff["Compare each line with<br/>the one drawn before"]
    Diff --> Damage["Damage the lines<br/>that differ"]
```

- **A new width shapes nothing.** The one exception is a word wider than a whole line: its grapheme clusters are shaped one by one the first time, and kept.
- **A streamed token costs its own word.** The words before it keep their glyphs, and the lines above the last ones keep their places.
- **Only changed lines are redrawn.** A token that lands on the last line damages that line, not the paragraphs above it. What follows the Text is redrawn only when the Text got higher.
- **The price.** A word at a time means more calls of HarfBuzz than a line at a time when a Text is first shaped, and kerning does not reach across a place where a line may end, such as a space.
- **Built-in line breaking** is UAX 14 of Unicode 15.0, all rules, without tailoring. Thai, Lao, Khmer and Burmese need a dictionary to find their words, which Gooey does not have, so their lines end at spaces and inside words that do not fit. The table is generated by `eng/build-line-break-table.py` from the Unicode Character Database.

## Font fallback

A chat message mixes scripts and symbols that no single font has. Gooey draws the characters a Text's font lacks from other installed fonts. It resolves them itself, from an ordered list of families looked up in the operating system's font list, so text falls back the same way on every platform that has the same fonts (ADR-0020).

```mermaid
flowchart TB
    Whole["Shape a unit<br/>with the font of the Text"] --> Missing{"A missing glyph (index 0),<br/>or maybe an emoji?"}
    Missing -- "no: nearly every Text" --> Done["One face for the unit"]
    Missing -- yes --> Split["Split into grapheme clusters"]
    Split --> Emoji{"Shown as emoji?"}
    Emoji -- yes --> Color["First color font of the chain<br/>that has the whole cluster"]
    Color -- "none has it" --> Has
    Emoji -- no --> Has{"Font of the Text<br/>has the cluster?"}
    Has -- yes --> Join["Join adjacent clusters<br/>of one font"]
    Has -- no --> Ask["IFontFallbackStrategy:<br/>first installed family<br/>that has the whole cluster"]
    Color --> Join
    Ask --> Join
    Join --> Each["Shape each stretch<br/>with its font"]
    Each --> Line["One baseline; the line is as tall as<br/>the tallest ascender and deepest descender;<br/>a Glyph Run per line and face"]
```

- **A Text that needs no fallback pays for none of it.** Each unit is shaped once, and the only additions are a look through the glyphs for a missing one, and through the characters for one high enough to be part of an emoji.
- **Clusters stay whole.** A letter and its combining marks, or an emoji made of several code points, come from one font. When no font has the whole cluster, the font that has its first character draws it. When no font has that either, the Text's own font draws its missing-glyph box.
- **One baseline.** Every run of a line sits on the same baseline. The line keeps at least the height of the Text's own font and grows when a fallback font reaches higher or lower, so `Text.Bounds` and the Damage cover what is drawn.
- **Found once.** A window keeps the face found for each character, so reshaping mixed text allocates 0 bytes once its fonts are found.
- **Default order.** `FontFallbackChain.Default` tries Segoe UI, Segoe UI Symbol and Segoe UI Emoji, then the Chinese, Japanese and Korean fonts, then fonts for other scripts. Han characters get their Simplified Chinese forms; an app for another language puts its own font first.
- **Not built yet.** The Unicode bidirectional algorithm (a paragraph whose first letter is right-to-left places its words and runs from right to left, and no more), and bold or italic faces.

```csharp
// Put a Japanese font first, so Han characters take their Japanese forms.
window.FontFallback = new FontFallbackChain(["Yu Gothic", .. FontFallbackChain.Default.Families]);

// Or decide per character with a Strategy of your own.
public sealed class IconsFirst : IFontFallbackStrategy
{
    private static readonly string[] _icons = ["My Icons", .. FontFallbackChain.Default.Families];

    public IReadOnlyList<string> SelectFamilies(ReadOnlySpan<char> cluster, FontFace face) =>
        cluster[0] is >= '\uE000' and <= '\uF8FF' ? _icons : FontFallbackChain.Default.Families;
}

// Tests assert on the Glyph Runs with a font system of their own on the recording backend.
var platform = new HeadlessPlatform { Fonts = new TestFonts() }; // Your IFontSystem, with coverage you know.
using var window = new Window(platform, new RecordingGpuBackend(), new WindowOptions("Test", new PixelSize(200, 100)));
```

## Color emoji

Emoji are **Color Glyphs**: a color font, such as Segoe UI Emoji, draws each as a picture in its own colors.

```mermaid
flowchart LR
    Cluster["Grapheme cluster<br/>shown as emoji"] --> Font["Color font of the<br/>Fallback Chain"]
    Font --> Shape["HarfBuzz: a sequence becomes<br/>the picture the font has for it"]
    Shape --> Run["Glyph Run<br/>(color and plain glyphs)"]
    Run --> Which{"Layers in the<br/>COLR table?"}
    Which -- yes --> Compose["DirectWrite rasterizes each layer;<br/>composed once into a color page"]
    Which -- no --> Coverage["Coverage page"]
    Compose --> Draw["Drawn in its own colors"]
    Coverage --> Tinted["Tinted with the Text color"]
```

- **Which clusters.** An emoji that Unicode shows in color by default (😀 🚀 ☕), a character followed by the emoji variation selector (❤️, the keycap 1️⃣), and a sequence that holds an emoji: a flag, a skin tone, a joined family, a tag flag. A symbol that is text by default (❤ ☂ ✔), or an emoji followed by the text variation selector (☕︎), falls back like any other character and takes the Text color where its font draws it in one color.
- **The color font comes first.** An emoji takes the first color font of the chain that has it, even when the font of the Text, or an earlier family such as Segoe UI Symbol, has it in one color.
- **Sequences stay whole.** A sequence is one grapheme cluster, so it comes from one font and one Glyph Run, and the font draws it as one picture where it has one. Segoe UI Emoji composes some families from several glyphs placed on each other. It has no country flags, so on Windows 🇸🇪 shows as the letters SE; a color font with flags, put first in the chain, draws them.
- **Never tinted.** The Text color does not change the colors of a Color Glyph. Its opacity does fade it, so a faded Text fades as a whole.
- **Color pages.** The Glyph Atlas keeps color pictures in pages of 1024 by 1024 pixels beside its coverage page. A page is added only when needed, up to four, and takes 4 MiB of video memory and as much upload memory. A window with no emoji has none. A color picture is rasterized once per size and drawn at the nearest whole pixel.
- **Cost.** One Glyph Run mixes both kinds in one draw call. A frame whose emoji are in the atlas allocates 0 bytes. When the four pages are full, emoji not drawn recently make room (below).
- **Limits.** Only color glyphs made of layers (`COLR` version 0, as in Segoe UI Emoji) are drawn in color. Fonts with only bitmaps, SVG or `COLR` version 1 paint graphs are not treated as color fonts. A layer painted "in the text color" within a color picture is painted black. Edges of color pictures blend in linear light, as glyph edges do. A color picture larger than 1,022 pixels is drawn in one color from the coverage page.

```csharp
// Emoji are drawn in color whatever the font of the Text, and the letters take the Text color.
window.AddText(new Point(8f, 8f), "Ship it 🚀 👨‍👩‍👧 ❤️", new Font("Segoe UI", 16f), Color.Black);

// An app with an emoji font of its own puts it first.
window.FontFallback = new FontFallbackChain(["Noto Color Emoji", .. FontFallbackChain.Default.Families]);

// A font system says which of its faces are color fonts.
var face = new FontFace("My Emoji", file, unitsPerEm, ascender, descender) { HasColorGlyphs = true };
```

## When the Glyph Atlas is full

The atlas has a fixed size: one coverage page of 2048 by 2048 pixels and up to four color pages. A dense screen with many sizes and scripts can need more over time, or even in one frame. The window keeps drawing either way.

```mermaid
flowchart TB
    Need["A glyph reaches the Damage"] --> Has{"In the atlas?"}
    Has -- yes --> Use["Add its instance;<br/>mark its row as drawn from"]
    Has -- no --> Room{"Room in a row,<br/>or for a new row or page?"}
    Room -- yes --> Raster["Rasterize into CPU memory;<br/>mark the row for upload"]
    Room -- no --> Pick["IGlyphEvictionStrategy picks adjacent rows<br/>that this pass has not drawn from"]
    Pick -- picked --> Evict["Evict their glyphs,<br/>join them into one empty room"] --> Raster
    Pick -- "none free" --> Flush["End the pass: upload, draw every region<br/>back to front up to this glyph"]
    Flush --> Need
```

- **Rows.** Glyphs of about the same height share a row. Rows are evicted whole, adjacent rows together when a taller glyph needs the room, so eviction never leaves holes too odd to fill.
- **Least recently drawn first.** The default `LeastRecentGlyphEvictionStrategy` picks the rows whose most recent use is oldest. "Used" means drawn: a glyph on screen that no Damage reaches ages too. It may be evicted, and is rasterized again when it is next redrawn. The pixels already in the window are not touched.
- **More than the atlas holds in one frame.** The renderer draws in passes. When every row is in use by the current pass, it draws what it has in every damaged region, in order, and then reuses the rows for the glyphs that follow. The order of Boxes, Glyph Runs and Images is kept, even within one Glyph Run.
- **Frames on the GPU are safe.** The atlas pixels live in CPU memory. The textures change only through copies recorded in the command list, so they happen after earlier frames have read the textures and before the draws that need the new pixels.
- **Cost.** A frame whose glyphs are all in the atlas allocates 0 bytes and uploads nothing. A frame that rasterizes copies only the written parts of rows. A frame that needs more than the atlas holds rasterizes many glyphs again on every redraw and is much slower than one that fits.
- **Seeing it.** `FrameRecord.Glyphs` reports the glyphs rasterized and evicted, the bytes uploaded, the extra passes, and the memory the atlas holds.
- **Limits.** A glyph larger than a coverage page (about 2,046 pixels) is not drawn. Color pages, once added, are kept until the window closes.

```csharp
// Look at what the atlas did in the last frame.
if (window.Timeline.TryGetLatest(out var frame))
    Console.WriteLine($"{frame.Glyphs.Rasterized} rasterized, {frame.Glyphs.Evicted} evicted, {frame.Glyphs.ExtraPasses} extra passes");

// Replace how rows are chosen for eviction.
var gpu = new Direct3D12Backend { GlyphEviction = new TopmostRows() };

public sealed class TopmostRows : IGlyphEvictionStrategy
{
    public bool TrySelectRows(ReadOnlySpan<GlyphAtlasRow> rows, int height, out int first, out int count)
    {
        for (first = 0; first < rows.Length; first++)
        {
            var total = 0;
            for (count = 0; first + count < rows.Length && !rows[first + count].IsInUse; count++)
            {
                total += rows[first + count].Height;
                if (total >= height)
                {
                    count++;
                    return true;
                }
            }
        }

        count = 0;
        return false;
    }
}
```

A strategy that picks rows in use, or rows too low for the glyph, makes drawing throw. When it declines and the current pass has drawn from a page in question, the renderer ends the pass and asks again. When ending the pass would free nothing more, the default strategy chooses instead, so the glyph is still drawn.

`dotnet run -c Release --project scenarios/Gooey.Scenarios -- --glyph-churn` runs a dense Scenario that cycles through many sizes and scripts, and prints these numbers (`--hardware` uses the GPU instead of WARP).

## Images

An Image is one textured quad, shaped by the same signed distance function as a Box, so its corners are just as smooth. Image quads travel in their own list of the frame packet. Each one says how many quads and Glyph Runs are drawn before it, so the three lists keep the order of the Elements.

```mermaid
sequenceDiagram
    participant App
    participant UI as UI thread
    participant R as Render thread
    participant GPU
    App->>UI: AddImage(bounds, picture)
    UI->>R: frame packet with an Image quad (picture, version, pixels)
    R->>GPU: create a texture, copy the pixels once
    App->>UI: picture.SetPixels(next), from any thread
    UI->>R: new version, Damage over every Image of the picture
    R->>GPU: copy into the same texture, no other upload
    App->>UI: remove the last Image of the picture
    UI->>R: frame packet that no longer names it
    R->>GPU: wait for earlier frames, release the texture
```

- **One texture per picture.** The renderer keys textures by `Picture`. A texture is uploaded when an Image of it first reaches the Damage, and again only when the version of the picture is newer.
- **Pixels stay put while a frame reads them.** A packet points at the pixels of the version it draws. `SetPixels` writes into another pooled buffer while a packet still holds the old one, so a video can replace pixels at its own pace without tearing and without allocating.
- **Premultiplied alpha, gamma sRGB.** A Picture stores premultiplied pixels, so filtering never mixes in the color of a transparent pixel. Blending is in gamma-encoded sRGB like Boxes (ADR-0027).
- **Shrinking stays sharp and calm.** A picture drawn smaller than its size is read with trilinear filtering from smaller levels (mipmaps), which the render thread makes by averaging, only for pictures that are drawn scaled down. At its natural size on whole pixels an Image shows exactly the pixels of the picture.
- **Cost.** Consecutive Images of one picture are one instanced draw call; each change of picture is another. A window that never shows an Image creates none of the pipeline for it.
- **Seeing it.** `FrameRecord.Pictures` reports the uploads of a frame and the textures held after it. The recording backend lists every Image quad with its picture, version, pixels and place.

```csharp
var gpu = new RecordingGpuBackend();
using var recorded = new HeadlessWindow(gpu, new PixelSize(320, 200));
recorded.Window.AddImage(new Rect(8f, 8f, 64f, 64f), picture);
recorded.RenderFrames();
Debug.Assert(gpu.LastFrame.Images.Span[0].Picture == picture);

var frames = new FrameRecord[1];
headless.Timeline.CopyRecent(frames); // On a window of Direct3D 12.
Console.WriteLine($"{frames[0].Pictures.Uploads} uploads, {frames[0].Pictures.TextureBytes} bytes of textures");
```

## Why this is fast

- **Few draw calls**: one per run of quads and one per run of Glyph Runs between them, whatever the number of glyphs and fonts.
- **No allocations**: instances are written straight into GPU-visible memory that stays mapped, and the draw list buffers are reused, so a frame allocates 0 bytes and uploads no glyph once its glyphs are in the atlas. A Text that grows past the room for its glyphs, words or lines doubles that room, so a streamed reply allocates now and then, not for every token.
- **Shared glyphs**: every "e" on screen uses the same atlas entry (the Flyweight pattern).
- **Shaping only on change**: changing one Text reshapes what changed of that Text and no other.
- **Damage tracking**: a change redraws the part of the window it changed (below), and an unchanged window presents no frame at all.

## Damage tracking

A dense window with one changing Element should cost about as much as that Element. So each frame packet carries its **Damage**: a few regions of whole pixels, outside of which the frame looks like the one before.

```mermaid
flowchart TB
    Change["An Element is added, changed,<br/>reordered or removed"] --> Mark["UI thread marks it"]
    Mark --> Regions["When the draw list is written:<br/>add the pixels it covered before<br/>and the pixels it covers now"]
    Moved["An Element is found elsewhere in the window,<br/>because it or an Element above it moved"] --> Regions
    Whole["Resize, new background,<br/>Invalidate(), first frame"] --> All["Damage everything"]
    Regions --> Merge{"IDamageStrategy:<br/>merge close regions,<br/>too much damaged?"}
    Merge -- "no" --> Few["Up to 8 regions<br/>that do not overlap"]
    Merge -- "yes" --> All
    Few --> Packet["FramePacket.Damage"]
    All --> Packet
    Packet --> History["Surface: DamageHistory<br/>adds it to every buffer"]
    History --> Redraw["Redraw what this buffer lacks,<br/>clipped to each region"]
    Redraw --> Present["Present1 with the Damage<br/>as dirty rectangles"]
```

- **Moving a parent.** An Element that is somewhere else than in the last draw list is damaged, so moving a parent damages where each Element of its subtree was and where it is now, and nothing else. Resizing a parent moves nothing below it and damages only the parent.
- **What an Element covers.** A Box covers its rectangle and one pixel around it, which its antialiased edge may reach. An Image covers what a Box of its rectangle would. A Text covers, for each of its lines, the ink of its glyphs, which HarfBuzz measures when the text is shaped, and two pixels around it; a change to its content damages only the lines that look different or moved; ink may reach outside the line, as stacked accents and swashes do. Each `GlyphRun` carries these pixels in `Bounds`.
- **Merging.** Regions that overlap are always merged, so nothing is blended twice. The default `MergingDamageStrategy` also merges regions when their union adds at most 4,096 unchanged pixels, keeps at most 8, and redraws everything once more than half of the window is damaged.
- **The draw list stays complete.** The packet still holds every quad, Glyph Run and Image quad. The renderer uploads and draws only those that reach a region, so the GPU's work follows the Damage. The UI thread still walks every Element to write the draw list.
- **Buffers lag behind.** A swap chain buffer holds an older frame than the previous one, so a surface keeps a `DamageHistory`: each buffer redraws the Damage of every packet since it was last drawn. The swap chain is flip sequential, which keeps buffer contents. A new or resized buffer, and so a lost surface that is created again, is redrawn whole whatever the packet says.
- **Replaced packets.** When the render thread is busy and a newer packet replaces one it never took, the newer packet takes over its Damage.
- **Same pixels.** On WARP, tests compare every frame of a series of changes with a full redraw of the same Elements and require identical pixels. The offscreen surface draws into two targets in turn, like the swap chain.

```csharp
// Replace how regions are merged. Here every change redraws the whole window, which helps to tell a damage bug from a drawing bug.
window.DamageStrategy = new MergingDamageStrategy { FullRedrawFraction = 0 };

// A backend that keeps earlier pixels redraws only what each of its buffers lacks.
var history = new DamageHistory(bufferCount: 2);
history.Reset(size);                      // new, resized or lost buffers
history.Add(packet.Damage.Span);
foreach (var region in history.Pending(index))
    Redraw(index, region, packet);
history.MarkDrawn(index);

// Tests assert exactly on damage through the recording backend.
box.Fill = Color.Black;                   // box is at (10, 10), 20 by 20 pixels
headless.RenderFrames();
Debug.Assert(gpu.LastFrame.Damage.Span[0] == new PixelRect(9, 9, 22, 22));
```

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

Speed does not excuse worse text: the renderer's glyphs must match Skia's quality (ADR-0002). Glyphs are placed at quarter-pixel horizontal positions and blended in linear light, and a line of Segoe UI at 16 pixels differs from Skia's rendering of the same glyph positions by 0.33 levels out of 255 on average, with the same number of solid and antialiased pixels (`docs/specs/core-framework/issues/13-draw-one-line-of-text.md`). Color emoji are drawn from their own pages of the atlas (above). See the design principles in `AGENTS.md`.
