# 33: Draw color emoji

Status: ready-for-agent
Type: task
Blocked by: 32

**What to build:** emoji in a Text show in color, including sequences such as flags, skin tones and joined families, which draw as one picture.

- [ ] Color glyphs come from the system emoji font through the fallback chain.
- [ ] The Glyph Atlas holds color pages next to its coverage pages, and a Glyph Run may use both.
- [ ] Emoji sequences shape to one glyph where the font has it, and are never split across lines or fonts.
- [ ] The Text color does not tint color glyphs.
- [ ] Frames with unchanged emoji allocate 0 bytes.
- [ ] Golden images cover emoji and sequences next to ordinary text.
- [ ] The guides in `docs/humans/` describe color glyphs.
