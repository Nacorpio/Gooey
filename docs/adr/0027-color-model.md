---
status: accepted
---

# Colors are four floats in extended sRGB, and gradients blend in OKLab

Gooey stores a color as a public 16-byte `Color` struct: four `float`s in extended sRGB, gamma-encoded as in CSS, with straight alpha. Values outside 0 to 1 hold wide-gamut colors such as Display P3 today and HDR colors later. The core converts to and from linear sRGB, Display P3, HSL, HSV, OKLab and OKLCH, and reads and writes CSS color syntax (hex, `rgb()`, `hsl()`, `oklch()`, `color(display-p3 …)`). Blending stays in gamma sRGB, as browsers do, so CSS parity holds (ADR-0019). Gradients interpolate in OKLab by default, and a Token chooses another space; Elements and `Path` (`docs/specs/vector/spec.md`) use the same interpolation, so the same gradient looks the same on both. Decided in the color spec (`docs/specs/color/spec.md`).

## Considered Options

- **Four bytes of sRGB**: compact, but it cannot hold wide-gamut colors and loses precision every time colors are mixed or converted.
- **Linear-light floats**: correct for physics, but CSS colors, Tokens and design tools all speak gamma-encoded sRGB, so every authored value would need converting and blending would no longer match browsers.
- **Gradients in sRGB**: matches older CSS, but midpoints between saturated colors turn gray and muddy; OKLab keeps them vivid, as modern CSS allows.

## Consequences

- Every Token, Element, path and Component uses one color type, and Automation carries colors as CSS strings.
- A `Color` is 16 bytes. Struct-of-arrays storage (ADR-0003) may pack color arrays to 8 bits per channel where the values allow, so dense screens do not pay four times the memory.
- The swap chain stays SDR sRGB, so colors outside sRGB display clipped until the renderer gains HDR swap chains; the Color Picker warns about them.
- One public `Contrast` utility (WCAG 2.2 and APCA) is built on this model and shared by every tool that judges readability.

Note (2026-11-30): glyph coverage is the one exception to blending in gamma sRGB. Text blends its antialiased edges in linear light, which ADR-0002's condition of text quality at Skia's level requires (core-framework ticket 13), so the edges of a translucent Text and of a translucent Box of the same color blend differently. Text colors are decoded from extended sRGB in the shader, but the render target view clamps them to sRGB, like every other color on the SDR swap chain.

Note (2026-12-07): `Color` stays the one canonical value that Elements, Styles and Animations store and the renderer draws. Where the Color Space an author wrote matters, as for the parser and formatter, the Color Picker and the values of Tokens and UI Documents, the core adds `AuthoredColor` (color spec ticket 10): a hand-written `[Union]` struct over `Color`, `DisplayP3`, `Hsl`, `Hsv`, `OkLab` and `OkLch`. It is not the `union` keyword, which boxes every struct case, and it never appears in per-frame data.
