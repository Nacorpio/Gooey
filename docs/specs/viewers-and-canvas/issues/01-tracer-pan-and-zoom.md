# 01: Tracer: Pan and Zoom

Status: ready-for-agent
Type: task
Blocked by: components Waves 1 to 3 and core-framework 49 (wheel and scrolling) and 55 (drag gestures)

**What to build:** a viewport that pans with the wheel and zooms with Ctrl+wheel around the pointer, steady at any distance from the origin.

- [ ] Pan and Zoom is a public Component with a camera transform in `double` world coordinates.
- [ ] The GPU receives `float` positions relative to the camera, rebased every frame; content 10^7 units from the origin at 10,000% zoom does not jitter.
- [ ] Hit testing runs in `double`.
- [ ] The wheel pans and Ctrl+wheel zooms, centered on the pointer.
- [ ] Zoom limits are a Token, 1% to 10,000% by default.
