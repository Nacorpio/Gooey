# 27: Wrap Text into lines

Status: ready-for-agent
Type: task
Blocked by: 25

**What to build:** a Text that does not fit its width breaks into lines and takes the height they need, so a streaming reply grows downward and pushes what follows.

- [ ] Text measures through the layout protocol: its height follows from the width it is given.
- [ ] Lines break at the places Unicode line breaking allows, at explicit line breaks, and inside a word only when the word alone does not fit.
- [ ] A Text can be set to stay on one line.
- [ ] Changing the width breaks the lines again without shaping unchanged text more than needed.
- [ ] Appending tokens to a long Text redraws only the lines that changed; the token stream Scenario streams a wrapped reply, and its gates are recorded again with the reason.
- [ ] Tests assert glyph positions on the recording backend, and golden images cover several widths.
- [ ] The glossary and the guides in `docs/humans/` say that Text has lines.
