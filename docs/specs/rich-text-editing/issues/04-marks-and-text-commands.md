# 04: Marks and the text Commands

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** every formatting action is a Command with a shortcut.

- [ ] `text.toggleBold`, `text.toggleItalic`, `text.toggleUnderline`, `text.toggleStrikethrough`, `text.toggleCode`, `text.insertLink`, `text.setHeading`, `text.toggleList`, `text.toggleQuote` and `text.setCodeBlock` are Commands with generated schemas.
- [ ] Default shortcuts: Ctrl+B, Ctrl+I, Ctrl+U, Ctrl+K, Ctrl+Alt+1 to 6 and so on.
- [ ] Each Command's `CanExecute` reports whether it applies at the current selection, and toggles report whether they are active.
- [ ] Toggling a Mark with an empty selection applies it to the next typed text.
