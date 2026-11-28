# 07: Path caching and DPI changes

Status: ready-for-agent
Type: task
Blocked by: 04, 05, 06

**What to build:** paths that cost almost nothing when unchanged and stay sharp when the DPI changes.

- [ ] Unchanged paths are reused across frames, in whatever form the probe chose (atlas entries, segment buffers or meshes), and the cache is bounded with eviction.
- [ ] Identical paths drawn many times share one cache entry.
- [ ] Moving a window to a monitor with another DPI scale redraws every path sharply on the next frame.
- [ ] Damage tracking covers paths like other draws: a path that does not change causes no redraw.
- [ ] Tests use the recording backend to check cache reuse, eviction and a DPI change.
