# 05: Tracer: Color Picker

Status: ready-for-agent
Type: task
Blocked by: 01, 02, 10, viewers-and-canvas 05 (Undo Stack)

**What to build:** users pick a color by eye or by value, end to end.

- [ ] An HSV square with hue and alpha sliders; alpha can be turned off.
- [ ] Hex and RGB inputs that accept CSS syntax when pasted.
- [ ] The picker holds an `AuthoredColor`: switching mode converts it, so the color stays the same, and moving a slider changes one channel of the case it holds, without a round trip through `Color`.
- [ ] A preview of the old and new color.
- [ ] Arrow keys move the area thumb; Shift moves it ten times further.
- [ ] The Value pattern carries the color as a CSS string, and each channel is exposed as a slider.
- [ ] Each change is one Undo Stack entry; a drag of the area thumb coalesces into one.
