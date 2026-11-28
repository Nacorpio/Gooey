# 03: Long lines, word wrap and whitespace

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** very long lines, wrapping and visible whitespace work without slowing anything down.

- [ ] Long lines are shaped in chunks of a fixed length (a Token) at safe break points and virtualized horizontally.
- [ ] A monospace fast path skips per-glyph advance lookups when the font is monospaced and no ligatures apply.
- [ ] Word wrap, drawn whitespace and tabs, tab size, line height and ligatures are settings.
- [ ] Scrolling across a 1 MB line allocates nothing per frame after warm-up.
