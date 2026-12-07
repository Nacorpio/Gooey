# 01: Incremental block parser

Status: ready-for-agent
Type: task
Blocked by: core-framework 01 (solution and CI)

**What to build:** a Markdown parser that keeps its state between appends, so text streaming in from a model re-parses only the last, still-open block, and closed blocks never change again. This creates `Gooey.Markdown` with its own parser, as the spec decides; it needs no window.

- [x] Appending text re-parses only the open block; closed blocks are immutable and keep their identity.
- [x] All CommonMark block structures parse: paragraphs, ATX and setext headings, thematic breaks, block quotes, lists, indented and fenced code blocks, HTML blocks (kept as raw text) and link reference definitions.
- [ ] The CommonMark spec tests for block structure pass, with Markdig as the reference where the spec is unclear.
- [ ] Appending allocates 0 bytes in steady state, and the parser works under NativeAOT. (Partly done: extending an open block whose buffer has room allocates nothing and a one-off NativeAOT publish worked. Opening and closing a block, growing a buffer and `MarkdownBlock.Text` on an open block still allocate, appends of tokens that do not end a line are not covered, and CI does not publish the parser under NativeAOT.)
- [x] Parsing a document in one piece and in many small appends gives the same result, checked by a test that splits the CommonMark examples at every position.

## Notes (2026-12-07)

Built in `src/Gooey.Markdown` (`MarkdownParser`, `MarkdownBlock`), with the guide `docs/humans/11-markdown-parsing.md`. Open items:

- **CommonMark examples (box 3 is still open).** The specification text (0.31.2, CC-BY-SA 4.0) is in `tests/Gooey.Tests/Markdown/`. The parser reads blocks only, so `MarkdownSpecTests` compares the rendered block structure with the specification's HTML for the 255 of 655 examples whose paragraph and heading text holds no inline syntax and no entities; all 255 pass. The other 400 need the inline parser (ticket 02) and are not compared yet. Markdig was not used as a reference: it is not a dependency of the test project, and no example turned out to be unclear.
- **Partial lines.** A line is parsed when its line ending arrives; the unfinished line is in `PendingText`. The Markdown View (ticket 05) has to show it after the open block, or the parser has to grow a preview of the open line.
- **Entities and case folding.** The info string of a fence and the destination and title of a link definition keep entities as written, and definition labels use an invariant case mapping rather than full Unicode case folding. Both belong with the inline parser.
- **Allocations.** "0 bytes" holds for appends that extend an open block whose buffer has room (tests: `MarkdownAllocationTests`). Opening a block, closing one, and growing a buffer allocate. NativeAOT was checked once by publishing a small app against the project; CI does not publish it yet.
