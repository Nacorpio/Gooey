# 01: Incremental block parser

Status: ready-for-agent
Type: task
Blocked by: core-framework 01 (solution and CI)

**What to build:** a Markdown parser that keeps its state between appends, so text streaming in from a model re-parses only the last, still-open block, and closed blocks never change again. This creates `Gooey.Markdown` with its own parser, as the spec decides; it needs no window.

- [ ] Appending text re-parses only the open block; closed blocks are immutable and keep their identity.
- [ ] All CommonMark block structures parse: paragraphs, ATX and setext headings, thematic breaks, block quotes, lists, indented and fenced code blocks, HTML blocks (kept as raw text) and link reference definitions.
- [ ] The CommonMark spec tests for block structure pass, with Markdig as the reference where the spec is unclear.
- [ ] Appending allocates 0 bytes in steady state, and the parser works under NativeAOT.
- [ ] Parsing a document in one piece and in many small appends gives the same result, checked by a test that splits the CommonMark examples at every position.
