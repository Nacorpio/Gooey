# 02: CSS color parser and formatter

Status: ready-for-agent
Type: task
Blocked by: 01, 10

**What to build:** apps write and read colors in CSS syntax.

- [ ] Parses hex (3, 4, 6 and 8 digits), `rgb()`, `hsl()`, `oklch()` and `color(display-p3 …)`, in modern and legacy syntax.
- [ ] The parser returns an `AuthoredColor` in the space the input was written in, and a `Color`-only overload converts it.
- [ ] `AuthoredColor.ToString()` returns the CSS string of the formatter.
- [ ] Invalid input fails with a message that names the problem, never with a wrong color.
- [ ] Formats a `Color` as the shortest exact CSS string: hex for sRGB, otherwise `color(display-p3 …)` or `oklch()`. Hex is used only when `round(channel × 255) / 255` equals the stored channel, and `rgb()` with decimals otherwise.
- [ ] Formats an `AuthoredColor` in the space it holds, and `Parse(Format(c)) == c` for every case, which a property test checks.
- [ ] Parsing allocates nothing for input given as a span.
