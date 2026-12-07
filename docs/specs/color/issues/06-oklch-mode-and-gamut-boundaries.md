# 06: OKLCH mode and gamut boundaries

Status: ready-for-agent
Type: task
Blocked by: 05, 10

**What to build:** designers pick perceptually even colors and see where the screen's gamut ends.

- [ ] An OKLCH mode with a lightness and chroma plane for the chosen hue.
- [ ] The plane draws the sRGB and Display P3 gamut boundaries, redrawn as the hue changes.
- [ ] HSL and OKLCH inputs. Switching to the OKLCH mode converts the `AuthoredColor` of the picker with `ConvertTo`, and does not clamp it: this ticket owns mapping a color into a gamut.
- [ ] Colors outside sRGB get a warning badge that says they display clipped.
