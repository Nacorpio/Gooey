# 13: Draw one line of text

Status: resolved
Type: task
Blocked by: 12

**What to build:** an app adds a text Element with a font, size and color, and the line renders at least as crisply as Skia renders it, which is ADR-0002's condition for its own renderer. Text is shaped with HarfBuzz (ADR-0020) and drawn from a Glyph Atlas.

- [x] Text is shaped with HarfBuzz, with the font found through the operating system.
- [x] Glyphs are rasterized into a Glyph Atlas and drawn as textured quads.
- [x] Blending is gamma-correct and glyphs are positioned at subpixel offsets.
- [x] A golden image on WARP matches a reference within a stated tolerance, and the comparison with Skia's output for the same text is recorded in this file.
- [x] Frames allocate 0 bytes once the text is shaped, and changing the text reshapes only that Element.

## Result

Resolved on 2026-11-30. An app adds a line with `Window.AddText(origin, content, new Font("Segoe UI", 16f), color)` and changes it through the returned `Text` handle.

- **Shaping and fonts.** The core defines `IFontSystem`, reached through `IPlatform.Fonts`, so the core keeps no native code (`CorePackageTests`). `WindowsFontSystem` in `Gooey.Platform.Windows` finds the regular face of a family through DirectWrite's system font collection and shapes with HarfBuzzSharp 15.0.0. As the HarfBuzz probe recommended, it loads `libHarfBuzzSharp.dll` from the app folder only and checks `hb_version_atleast(15, 0, 0)`. The UI thread shapes a Text before the next frame only when its text or font changed, and `FrameRecord.ShapedTextElements` counts the Texts shaped for each frame.
- **Atlas and quads.** The frame packet carries Glyph Runs and positioned glyphs next to the quads; each run records how many quads are drawn before it, so Boxes and Texts draw in the order they were added. On the render thread, DirectWrite rasterizes each glyph once by glyph index, with grayscale antialiasing in the natural rendering mode, into a 2048 by 2048 8-bit atlas that is written straight into a mapped upload buffer, and only new rows are copied to the texture. Each glyph is one instanced quad that covers whole pixels, and consecutive Glyph Runs with no Box between them draw as one call.
- **Blending and subpixel positions.** Glyphs are drawn through an `_SRGB` view of the render target (the offscreen target is now created typeless for this), so they blend in linear light, with Direct2D's enhanced contrast curve at 0.5 on the coverage. Glyphs are rasterized at four horizontal positions within a pixel, as Skia does, and the baseline snaps to whole pixels.
- **Allocations.** Steady-state frames allocate 0 bytes on the UI thread, and on the render thread once the glyphs are in the atlas (`TextRenderingTests.Frames_allocate_nothing_once_the_text_is_shaped`, which also moves the line by quarter pixels).

Tests: `TextTests` (recording backend: one run per Text, baseline and advances, fractional positions, the `ffi` ligature of Calibri, the font file found through the operating system, reshaping only the changed Text, draw order among Boxes) and `TextRenderingTests` (WARP: solid stems and antialiased edges, the golden image, linear-light blending, quarter-pixel moves, draw order among Boxes, consecutive Texts drawn by one call, 0-byte frames). The NativeAOT smoke app now draws a Box and a line of text, publishes with no warnings and runs to a clean exit on a hardware swap chain.

### Golden image

`tests/Gooey.Tests/Golden/text-line.png`: `Hamburgefonstiv` in Segoe UI at 16 pixels, black on white, at (4, 4) in a 160 by 32 window, rendered on WARP. The tolerance is **8 levels out of 255 per channel**: DirectWrite rasterizes the glyphs and may round a few edge pixels differently on other Windows builds, while a wrong position, weight or blend differs by far more.

### Comparison with Skia

Skia rendered the same text with SkiaSharp 3.119.4 (Skia m119) on the CPU raster backend: the same font file, the same HarfBuzz glyph positions, the same rounded baseline, `SKFont { Subpixel = true, Edging = Antialias, Hinting = Normal }`, black on white. Measured on the red channel of the 160 by 32 image (5,120 pixels), where "solid" is a level below 16 and "partial" is from 16 to 239:

| Rendering | Ink, in pixels of full coverage | Solid pixels | Partial pixels | Mean difference from Skia | Largest difference | Pixels differing by more than 32 |
| --- | --- | --- | --- | --- | --- | --- |
| Skia m119 | 327.9 | 196 | 378 | | | |
| **Gooey (chosen): natural mode, contrast 0.5** | 321.2 | 196 | 378 | 0.33 | 8 | 0 |
| Gooey, natural mode, contrast 1.0 | 337.5 | 196 | 378 | 0.48 | 9 | 0 |
| Gooey, natural symmetric mode, contrast 1.0 | 331.1 | 155 | 433 | 2.51 | 119 | 112 |
| Gooey, natural symmetric mode, contrast 0.5 | 312.0 | 155 | 433 | 2.44 | 133 | 109 |
| Gooey, natural symmetric mode, no contrast | 286.4 | 155 | 415 | 3.08 | 152 | 146 |

With DirectWrite's natural rendering mode, Gooey's line has exactly as many solid and partial pixels as Skia's, so it is as crisp, and its weight is within 2 % of Skia's; no pixel differs by more than 8 levels. The symmetric mode antialiases horizontal stems vertically as well, which looked softer and differed from Skia by up to 152 levels, so it was rejected. The comparison program was a throwaway console app outside the repo.

### Left for later

- The atlas never evicts glyphs; when its 2048 by 2048 pixels are full, drawing a new glyph throws. Eviction belongs with the dense-text work of M3.
- `HarfBuzzSharp.NativeAssets.Win32` copies a 29 MB `libHarfBuzzSharp.pdb` into every publish folder, as the probe noted; release packaging should leave it out.
- Only the regular face of a family is found; weights, styles and font fallback come with M3 and M5.
