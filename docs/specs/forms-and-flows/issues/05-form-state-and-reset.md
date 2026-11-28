# 05: Form state and reset

Status: ready-for-agent
Type: task
Blocked by: 01, and window-chrome 07 (window Commands)

**What to build:** the Form knows what changed, what was visited and what is valid, resets cleanly, and protects unsaved work.

- [ ] The Form tracks, per Field and in total, whether the value changed, whether the Field was visited, and whether it is valid.
- [ ] `form.reset` restores the original values and clears visited state.
- [ ] Submit is disabled while the Form is invalid; an option keeps it enabled and shows every error when clicked.
- [ ] A changed Form reports unsaved state to its window, so `window.close` asks before closing.
- [ ] Tests cover each state, reset, both submit modes and the close confirmation.
