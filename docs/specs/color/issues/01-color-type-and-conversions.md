# 01: `Color` type and conversions

Status: ready-for-agent
Type: task
Blocked by: none

**What to build:** one public color type that the whole framework uses, as ADR-0027 decides.

- [ ] `Color` is a public 16-byte struct in the core: four `float`s in extended sRGB, gamma-encoded, with straight alpha.
- [ ] Conversions to and from linear sRGB, Display P3, HSL, HSV, OKLab and OKLCH.
- [ ] Values outside 0 to 1 survive every conversion.
- [ ] Tests check published reference values (CSS Color 4 samples, OKLab reference pairs) and round trips through every space.
