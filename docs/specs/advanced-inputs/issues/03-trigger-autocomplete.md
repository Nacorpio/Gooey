# 03: Trigger autocomplete

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** typing `@`, `#` or `:` in any Text Box suggests people, channels or emoji at the caret, and inserts the choice as a token.

- [ ] Trigger characters start a suggestion session at the caret, each with its own suggestion source; apps register their own triggers.
- [ ] Built-in triggers: `@` for mentions and `#` for channels with app-supplied sources, and `:` for emoji shortcodes from the identity-and-reactions data, faked until identity-and-reactions Stage 2.
- [ ] An accepted item is inserted as an inline token Element that is selected and deleted as a whole.
- [ ] Esc or typing a space without a match ends the session and leaves the text as typed.
- [ ] Tests cover each trigger, insertion, deletion of tokens and ending a session.
