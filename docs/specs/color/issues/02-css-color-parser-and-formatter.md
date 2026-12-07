# 02: CSS color parser and formatter

Status: resolved
Type: task
Blocked by: 01, 10

**What to build:** apps write and read colors in CSS syntax.

- [x] Parses hex (3, 4, 6 and 8 digits), `rgb()`, `hsl()`, `oklch()` and `color(display-p3 …)`, in modern and legacy syntax. It also reads `oklab()` and `color(srgb …)`, which the formatter writes for the OkLab case and for sRGB colors outside the gamut.
- [x] The parser returns an `AuthoredColor` in the space the input was written in, and a `Color`-only overload converts it.
- [x] `AuthoredColor.ToString()` returns the CSS string of the formatter.
- [x] Invalid input fails with a message that names the problem, never with a wrong color.
- [x] Formats a `Color` as the shortest exact CSS string: hex when `round(channel × 255) / 255` equals every stored channel, `rgb()` with decimals for another color inside sRGB, and `color(srgb …)` outside it. Colors written in another space are formatted in that space (see below), so `color(display-p3 …)` and `oklch()` are what a Display P3 or OKLCH color becomes.
- [x] Formats an `AuthoredColor` in the space it holds, and `Parse(Format(c)) == c` for every case, which a property test checks, for channels in the ranges CSS allows: reading clamps the alpha to 0 to 1, `rgb()` to 0 to 1, and a negative lightness, saturation or chroma to 0. The exception is `Hsv`, which CSS has no syntax for: it is written as sRGB, and the test checks that it is the same color.
- [x] Parsing allocates nothing for input given as a span.
