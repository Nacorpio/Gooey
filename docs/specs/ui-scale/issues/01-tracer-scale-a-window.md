# 01: Tracer: scale a window

Status: ready-for-agent
Type: task
Blocked by: desktop-integration 04 (per-monitor DPI)

**What to build:** an app sets a UI Scale, and the window's content grows or shrinks as a whole, through the same path as a DPI change.

- [ ] The effective scale of a window is the monitor's DPI scale multiplied by the UI Scale, and layout stays in device-independent units.
- [ ] Text, spacing, icons, images and hit targets all follow the effective scale; Density and the text-size setting are unaffected and combine with it.
- [ ] A change runs layout once, re-rasterizes glyphs and Paths at the new scale and redraws once; the window's outer size does not change.
- [ ] Frames after a change allocate 0 bytes.
- [ ] Golden images at 100 %, 150 % and 200 % UI Scale match the same screen at the same effective DPI scale.
- [ ] Changing the DPI with a UI Scale set keeps the product correct, tested through the platform service in a headless window.
