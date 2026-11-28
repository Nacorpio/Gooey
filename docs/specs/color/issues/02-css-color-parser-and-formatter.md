# 02: CSS color parser and formatter

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** apps write and read colors in CSS syntax.

- [ ] Parses hex (3, 4, 6 and 8 digits), `rgb()`, `hsl()`, `oklch()` and `color(display-p3 …)`, in modern and legacy syntax.
- [ ] Invalid input fails with a message that names the problem, never with a wrong color.
- [ ] Formats a color as the shortest exact CSS string: hex for sRGB, otherwise `color(display-p3 …)` or `oklch()`.
- [ ] Parsing allocates nothing for input given as a span.
