# 08: Code blocks with syntax highlighting

Status: ready-for-agent
Type: task
Blocked by: 04, 05, and the first built-in Components from the `components` spec (not yet written) for the copy button

**What to build:** code blocks show syntax highlighting, a language label and a copy button, without slowing the frame loop.

- [ ] Highlighting uses the highlighter chosen in ticket 04, runs off the UI thread, and is cached per block.
- [ ] A code block that is still streaming shows plain text first and highlighted text as soon as it is ready, re-highlighting only what changed.
- [ ] The language label shows the fence's language; unknown languages render as plain text.
- [ ] A copy button copies the block's text through a Command, so Key Bindings and Agents can copy too.
- [ ] Highlighting colors are Tokens, so Themes set them.
- [ ] Golden images cover highlighted blocks in the first supported languages.
