# 04: Highlighted Text

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** text with its matches drawn in color, without shifting as the user types.

- [ ] Highlighted Text takes a query with an `ITextMatcher`, or precomputed ranges as UTF-16 offsets snapped to grapheme boundaries.
- [ ] Matches draw through a `Match` Part with color and background Tokens, without reshaping glyphs.
- [ ] Automation exposes the matches as a text attribute and reports the match count.
- [ ] Golden images at each Density and Theme; a test checks that typing a longer query does not change the text's layout.
