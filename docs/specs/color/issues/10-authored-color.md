# 10: `AuthoredColor`

Status: resolved
Type: task
Blocked by: 01

**What to build:** a color together with the Color Space it was written in, so that a parsed `oklch(…)` formats back as `oklch(…)` and the Color Picker keeps its mode and its channels without drifting through `Color`. `Color` stays the one canonical value that Elements, Styles and Animations store and the renderer draws; an `AuthoredColor` is for what an author wrote: the parser's result, the Color Picker's value and the values of Tokens and UI Documents.

- [x] `AuthoredColor` is a public struct in the core, written by hand with `[Union]`, a tag, `HasValue` and one `TryGetValue` per case, not with the `union` keyword, which boxes every struct case (`docs/research/csharp-15.md`). Creating one and reading it allocates nothing, and a `switch` over its cases is checked for exhaustiveness.
- [x] Its cases are `Color` (sRGB), `DisplayP3`, `Hsl`, `Hsv`, `OkLab` and `OkLch`. `LinearSrgb` is not a case: it is a working space that nobody writes colors in. A case keeps the numeric units of its type (hue in degrees, channels from 0 to 1); CSS units such as `%` belong to the parser and the formatter only.
- [x] A `ColorSpace` enum names the case, and `Space` returns it without a `switch`.
- [x] `ToColor()` returns the canonical `Color`, and `ConvertTo(ColorSpace)` returns the same color in another case, through `Color`. Neither clamps or gamut-maps: values outside 0 to 1 survive, and mapping a color into a gamut is ticket 06.
- [x] `default(AuthoredColor)` has `HasValue` `false`, and `ToColor()` and `ConvertTo` throw `InvalidOperationException` on it.
- [x] `==` and `Equals` are structural: the same case and the same channels. `IsSameColorAs(AuthoredColor)` compares the two after conversion to `Color`, with a small tolerance.
- [x] Every case converts to `AuthoredColor` implicitly. `ToString()` returns the case until ticket 02 writes the formatter, and then returns the CSS string (a line of ticket 02).
- [x] Tests cover: each case round trips through `TryGetValue`; an exhaustive `switch`; `ToColor()` and `ConvertTo` agree with the conversions of `Color` for the reference values of ticket 01; `default`; structural equality against `IsSameColorAs`; and a zero-allocation test that creates and reads values after warm-up.
- [x] ADR-0027 has a dated note about it, and `CONTEXT.md` has an **Authored Color** entry beside **Color Space**.

**Consumers:** ticket 02 (the parser returns it, the formatter keeps its space), ticket 05 (the picker holds one) and ticket 06 (the OKLCH mode converts one). Tokens and UI Documents keep the space of the value an author wrote through it when the styling spec reaches them.
