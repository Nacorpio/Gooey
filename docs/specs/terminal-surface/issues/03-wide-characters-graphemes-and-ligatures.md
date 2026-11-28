# 03: Wide characters, grapheme clusters and ligatures

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** text in any script lines up correctly in the grid: East Asian wide characters take two cells, grapheme clusters stay in one cell, and programming fonts show their ligatures.

- [ ] Text is shaped with HarfBuzz (ADR-0020), and each grapheme cluster occupies one or two cells by its width.
- [ ] East Asian wide characters take two cells, and the cursor and selection treat them as one character.
- [ ] Ligatures in programming fonts are drawn across their cells without shifting the grid.
- [ ] Shaped runs are cached per row, so unchanged rows are not reshaped.
- [ ] Golden images cover wide characters, combining marks, emoji sequences and ligatures.
