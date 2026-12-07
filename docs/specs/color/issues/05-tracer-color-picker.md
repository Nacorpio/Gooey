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

**Progress.** The core had no input events, Behaviors, Automation, Styles, Slider, Text Box or Popover when this ticket was started, so the Component could not be built. `ColorPickerModel` (and `AuthoredColor.GetChannel` and `WithChannel`) were built first, as agreed with the author, and cover the boxes below that need no input or drawing. The rest waits for core M4, M5 and M7 and components Waves 1 to 3.

Done in the model, with tests:

- Holding an `AuthoredColor`, mode switching that converts, and a slider that changes one channel of the case without a round trip through `Color`.
- The old and the new color for the preview (`Original` and `Current`).
- Arrow steps and Shift steps of the area thumb.
- The CSS string as the value (`Text`, `TrySetText`) and each channel described for a slider (`DescribeChannel`).
- One Undo Stack step per change, and one per drag (0 bytes while dragging).

Still open: the HSV square, the hue and alpha sliders and the preview drawn as Elements, the hex and RGB inputs, pointer and keyboard input, the Automation Value pattern and slider exposure, and the golden images.
