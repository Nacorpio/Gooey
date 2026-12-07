# 01: `Color` type and conversions

Status: resolved
Type: task
Blocked by: none

**What to build:** one public color type that the whole framework uses, as ADR-0027 decides.

- [x] `Color` is a public 16-byte struct in the core: four `float`s in extended sRGB, gamma-encoded, with straight alpha.
- [x] Conversions to and from linear sRGB, Display P3, HSL, HSV, OKLab and OKLCH.
- [x] Values outside 0 to 1 survive every conversion.
- [x] Tests check published reference values (CSS Color 4 samples, OKLab reference pairs) and round trips through every space.
