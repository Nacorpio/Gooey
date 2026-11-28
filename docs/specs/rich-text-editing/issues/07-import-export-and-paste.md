# 07: Markdown and HTML import and export, and paste

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** documents load and save as Markdown and HTML, and pasted content fits the Schema.

- [ ] Import and export of Markdown (CommonMark with GFM extensions) through the Markdown parser, and of HTML.
- [ ] Pasted HTML is sanitized into the Schema: unknown nodes become paragraphs, unknown Marks are dropped, and scripts, styles and event attributes never survive.
- [ ] Plain text that looks like Markdown is parsed as Markdown; Ctrl+Shift+V pastes plain text.
- [ ] Round-trip tests on the CommonMark and GFM examples; paste tests on samples from Word, Google Docs and browsers, and on hostile HTML (scripts, event attributes, nesting 1,000 levels deep, malformed tables).
