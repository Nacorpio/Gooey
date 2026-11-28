# 05: Input Rules, IME and spell checking

Status: ready-for-agent
Type: task
Blocked by: 03, 04

**What to build:** typed Markdown shortcuts become structure, IME input works, and misspelled words are underlined.

- [ ] A public Input Rules registry with the default rules: `# ` to `###### `, `- `, `* `, `1. `, `> `, three backticks, `**x**`, `_x_` and backtick code.
- [ ] Each rule is its own Undo Stack entry, so Ctrl+Z right after a rule undoes only the conversion.
- [ ] IME composition text shows in place and becomes one Step on commit.
- [ ] `ISpellChecker` is a public Strategy; the Windows default uses the system spell checker; misspellings are underlined and the context menu offers suggestions.
- [ ] Tests use scripted Input Events, including IME composition, and a fake `ISpellChecker`.
