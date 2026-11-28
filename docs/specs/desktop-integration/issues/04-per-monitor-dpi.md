# 04: Per-monitor DPI

Status: ready-for-agent
Type: task
Blocked by: core-framework 13 (text), and core-framework M3 (layout), not yet ticketed

**What to build:** a Gooey window stays crisp and correctly sized on every monitor, including when it moves between monitors with different scale factors.

- [ ] Windows are Per-Monitor V2 aware, and layout works in device-independent units.
- [ ] Moving a window to a monitor with a different DPI resizes it as Windows suggests, re-rasterizes glyphs at the new scale and redraws once.
- [ ] Text and shapes stay crisp at each scale, checked with golden images at 100 %, 150 % and 200 %.
- [ ] A DPI change causes no allocations in steady-state frames afterwards.
- [ ] Tests change the DPI through the platform service in a headless window.
