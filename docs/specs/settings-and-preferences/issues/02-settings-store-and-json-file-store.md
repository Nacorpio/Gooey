# 02: ISettingsStore and the JSON file store

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** settings are stored per user in a JSON file that survives crashes and picks up outside edits.

- [ ] `ISettingsStore` is a public Strategy in the core package.
- [ ] The default store writes `%LOCALAPPDATA%\<app>\settings.json` atomically (a temporary file, then a replace), debounced by a Token (500 ms by default).
- [ ] The store watches its file and reloads it after outside edits; changed values arrive as Signal updates.
- [ ] A malformed file is ignored, the last good values stay, and the error is reported for an Info Bar.
- [ ] Tests use a temporary folder to check atomic writes, debouncing, reloading and malformed files, and a fake store for everything else.
