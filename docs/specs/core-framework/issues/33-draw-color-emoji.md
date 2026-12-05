# 33: Draw color emoji

Status: resolved
Type: task
Blocked by: 32

**What to build:** emoji in a Text show in color, including sequences such as flags, skin tones and joined families, which draw as one picture.

- [x] Color glyphs come from the system emoji font through the fallback chain.
- [x] The Glyph Atlas holds color pages next to its coverage pages, and a Glyph Run may use both.
- [x] Emoji sequences shape to one glyph where the font has it, and are never split across lines or fonts.
- [x] The Text color does not tint color glyphs.
- [x] Frames with unchanged emoji allocate 0 bytes.
- [x] Golden images cover emoji and sequences next to ordinary text.
- [x] The guides in `docs/humans/` describe color glyphs.

## Comments

### Implementer notes

- Which clusters are emoji is decided in `EmojiPresentation` (UTS 51): the `Emoji_Presentation` property (a table taken from Unicode 17), the variation selectors, and sequences. `TextShaper` gives those clusters the first color font of the Fallback Chain, even when the font of the Text has them in one color. Text-presentation clusters resolve as before. `IFontFallbackStrategy` is therefore also asked about emoji clusters that the font of the Text has.
- The only new public member is `FontFace.HasColorGlyphs`. A font system sets it. `WindowsFontSystem` sets it for faces with `COLR` base glyphs and a `CPAL` table. The ink of a color glyph is the union of what HarfBuzz measures and the outlines of its version 0 layers (`ColorLayerTable`). HarfBuzz alone measures the version 1 paint of a glyph that has one, which was smaller than the layers with the emoji font of the `windows-2025` runner (CI run 47509772584), and so left pixels outside the Damage. `Fonts/GooeyTestLayers.ttf` reproduces this on any machine, and `Gooey.Platform.Windows` shows its internals to the tests so they can open it.
- The D3D12 backend decides per glyph. DirectWrite (`TranslateColorGlyphRun`) gives the layers, which are composed once on the CPU into premultiplied BGRA on a color page (1024 x 1024, at most four, created when first needed). One draw call reads the coverage page and the color pages. The recording backend needed no change.
- `ColorEmojiRenderingTests` use the installed Segoe UI and Segoe UI Emoji. They compare pixels and colors, not stored artwork.
- `Golden/emoji.png` uses Segoe UI and Segoe UI Emoji and is skipped unless the revision of Segoe UI Emoji is 1.29. `Golden/emoji-sequences.png` uses Segoe UI, WARP and the committed `Fonts/GooeyTestEmoji.ttf`, which `Fonts/build-test-emoji-font.py` builds with fontTools 4.63.0.

### Gaps

- Only `COLR` version 0 color fonts are drawn in color. Fonts with only `CBDT`, `sbix`, SVG or `COLR` version 1 are not treated as color fonts.
- CI was not run. The assumption that Segoe UI Emoji on the `windows-2025` runner keeps `COLR` version 0 layers is not verified. `emoji.png` is probably skipped there.
- Segoe UI Emoji (1.29) has no country flags, so flags show as letters. A flag as one picture is verified only with the test font. Segoe UI Emoji composes some families from several glyphs of one font.
- A layer in the text color within a color glyph is painted black. A glyph whose layers are all in the text color is drawn as coverage.
- Color edges blend in linear light, while Images blend in gamma. Color glyphs snap to whole pixels.
- A full set of color pages throws (ticket 34). A color picture too large for a page is drawn as coverage.
- No public seam replaces the color glyph rasterizer.
- A Text is one line today. Wrapping (ticket 27) must not break inside a grapheme cluster.
- A cluster shown as text that only a color font has is still drawn in color.
- The color tests also passed once on the hardware adapter. The Direct3D 12 debug layer was not run. Frame times were not judged apart from the token stream gate.
