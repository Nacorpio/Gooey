# 44: Hot reload a Theme file

Status: resolved
Type: task
Blocked by: 43

**What to build:** in development, saving a Theme file restyles the running window without a restart (ADR-0014).

- [x] A window can watch a Theme file in debug builds and reloads it when it changes.
- [x] A reload rebuilds the resolved tables once and redraws only the Elements whose values changed.
- [x] A file that is invalid keeps the last valid Theme and reports the problems by Token name.
- [x] Nothing is watched, and nothing is compiled in, in a trimmed release build.
- [x] A headless test rewrites a Theme file and observes the new colors.

## Comments

Resolved. `ThemeFileWatcher.Watch(path, loader, themeSignal, resolveBase)` returns `null` unless `HotReload.IsSupported`, so a release build creates no watcher. A save is loaded after a 100 ms pause; a valid file is written to the Theme Signal (queued to the next frame from the watcher thread), and an invalid one keeps the last valid Theme and is reported by Token name. `eng/Test-HotReloadTrimmed.ps1` now also checks that `ThemeFileWatcher.Reload` and `TryRead` are absent from the release NativeAOT publish and present in the control; the smoke app calls `Watch` for that. Two headless tests rewrite a real file and observe the new colors, the unchanged Token's Signal not being notified, and the invalid file being kept out.
