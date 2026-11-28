# 04: OKLab gradient interpolation in the renderer

Status: ready-for-agent
Type: task
Blocked by: 01, core M1 (renderer), not yet ticketed

**What to build:** gradients blend without muddy middles, and look the same on Elements and paths.

- [ ] Gradients on Elements interpolate in OKLab by default; a Token chooses sRGB, linear sRGB, OKLCH or HSL instead.
- [ ] Vector ticket 05 uses the same interpolation, so a `Path` and an Element with the same gradient draw the same pixels.
- [ ] Golden images (WARP) compare OKLab and sRGB gradients between saturated colors.
