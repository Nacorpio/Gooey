# 44: Hot reload a Theme file

Status: ready-for-agent
Type: task
Blocked by: 43

**What to build:** in development, saving a Theme file restyles the running window without a restart (ADR-0014).

- [ ] A window can watch a Theme file in debug builds and reloads it when it changes.
- [ ] A reload rebuilds the resolved tables once and redraws only the Elements whose values changed.
- [ ] A file that is invalid keeps the last valid Theme and reports the problems by Token name.
- [ ] Nothing is watched, and nothing is compiled in, in a trimmed release build.
- [ ] A headless test rewrites a Theme file and observes the new colors.
