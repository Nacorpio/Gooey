# 01: Draw a cell grid with colors and attributes

Status: ready-for-agent
Type: task
Blocked by: core-framework 13 (text), and core-framework M2 (Components), not yet ticketed

**What to build:** an app adds a Terminal Surface and writes styled text into its cells, and the grid draws crisply and cheaply. This creates the `Gooey.Terminal` package and the lowest of its three layers: the Terminal Surface knows nothing about commands or processes.

- [ ] Cells are stored as structs of arrays (ADR-0003): code point or grapheme index, foreground and background color, and attributes (bold, italic, underline styles, strikethrough, inverse, dim, blink).
- [ ] Colors support the 16 ANSI colors, the 256-color palette and 24-bit true color.
- [ ] Each cell draws as one glyph quad from the glyph atlas, with backgrounds batched (ADR-0002).
- [ ] Damage is tracked per row: writing to one row re-records only that row, and an idle surface presents 0 frames (ADR-0007).
- [ ] The grid is designed for a pseudo-terminal from the start (decision 1 of the spec), with a cursor and a write API that the escape sequence parser later drives.
- [ ] Golden images on WARP cover every attribute and color mode, and frames allocate 0 bytes in steady state.
