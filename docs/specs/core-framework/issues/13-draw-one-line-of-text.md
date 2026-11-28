# 13: Draw one line of text

Status: ready-for-agent
Type: task
Blocked by: 12

**What to build:** an app adds a text Element with a font, size and color, and the line renders at least as crisply as Skia renders it, which is ADR-0002's condition for its own renderer. Text is shaped with HarfBuzz (ADR-0020) and drawn from a glyph atlas.

- [ ] Text is shaped with HarfBuzz, with the font found through the operating system.
- [ ] Glyphs are rasterized into a glyph atlas and drawn as textured quads.
- [ ] Blending is gamma-correct and glyphs are positioned at subpixel offsets.
- [ ] A golden image on WARP matches a reference within a stated tolerance, and the comparison with Skia's output for the same text is recorded in this file.
- [ ] Frames allocate 0 bytes once the text is shaped, and changing the text reshapes only that Element.
