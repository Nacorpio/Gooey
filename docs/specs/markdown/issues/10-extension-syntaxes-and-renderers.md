# 10: Extension syntaxes and replaceable block renderers

Status: ready-for-agent
Type: task
Blocked by: 05

**What to build:** an app adds its own Markdown syntax, such as `@mention` or tool-call blocks, and its own renderer for it, and can replace how any built-in block kind renders.

- [ ] The parser accepts registered extension syntaxes, both inline and block level, that take part in incremental parsing.
- [ ] Each block kind's renderer is a replaceable strategy; an app can replace a built-in renderer or add one for its own syntax.
- [ ] A sample `@mention` extension parses, renders as a custom Element and streams correctly, as an end-to-end test.
- [ ] `docs/humans/09-extending-gooey.md` gains the Markdown extension seam.
