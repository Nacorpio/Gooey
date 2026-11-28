# 08: Box drawing, block elements, emoji and symbols

Status: ready-for-agent
Type: task
Blocked by: 03, and core-framework M3 (color emoji and font fallback), not yet ticketed

**What to build:** tables, borders, progress bars and prompts built from symbols look pixel-perfect, and emoji show in color.

- [ ] Box-drawing characters and block elements are drawn by the renderer itself, so lines meet exactly across cells at every size and DPI.
- [ ] Color emoji come from the system emoji font through core's RGBA atlas pages and fallback chains.
- [ ] Powerline and Nerd Font symbols render when such a font is installed, through the fallback chain.
- [ ] Golden images cover box drawing at several sizes, block elements, emoji and symbols.
