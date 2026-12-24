# 01: Incremental block parser

Status: ready-for-agent
Type: task
Blocked by: core-framework 01 (solution and CI)

**What to build:** a Markdown parser that keeps its state between appends, so text streaming in from a model re-parses only the last, still-open block, and closed blocks never change again. This creates `Gooey.Markdown` with its own parser, as the spec decides; it needs no window.

- [x] Appending text re-parses only the open block; closed blocks are immutable and keep their identity.
- [x] All CommonMark block structures parse: paragraphs, ATX and setext headings, thematic breaks, block quotes, lists, indented and fenced code blocks, HTML blocks (kept as raw text) and link reference definitions.
- [x] The CommonMark spec tests for block structure pass, with Markdig as the reference where the spec is unclear. (255 examples are compared in full and 584 of 655 by block structure; no example was unclear, so Markdig was not needed.)
- [x] Appending allocates 0 bytes in steady state, and the parser works under NativeAOT. (Steady state means extending an open block: tokens that end a line and tokens that do not, in paragraphs, code blocks and list items. Opening and closing a block and growing a buffer allocate by design, as a block keeps its identity. CI publishes and runs `samples/Gooey.Markdown.Smoke` under NativeAOT.)
- [x] Parsing a document in one piece and in many small appends gives the same result, checked by a test that splits the CommonMark examples at every position.

## Notes (2026-12-07)

Built in `src/Gooey.Markdown` (`MarkdownParser`, `MarkdownBlock`), with the guide `docs/humans/11-markdown-parsing.md`. Open items:

- **CommonMark examples (box 3 is still open).** The specification text (0.31.2, CC-BY-SA 4.0) is in `tests/Gooey.Tests/Markdown/`. The parser reads blocks only, so `MarkdownSpecTests` compares the rendered block structure with the specification's HTML for the 255 of 655 examples whose paragraph and heading text holds no inline syntax and no entities; all 255 pass. The other 400 need the inline parser (ticket 02) and are not compared yet. Markdig was not used as a reference: it is not a dependency of the test project, and no example turned out to be unclear.
- **Partial lines.** A line is parsed when its line ending arrives; the unfinished line is in `PendingText`. The Markdown View (ticket 05) has to show it after the open block, or the parser has to grow a preview of the open line.
- **Entities and case folding.** The info string of a fence and the destination and title of a link definition keep entities as written, and definition labels use an invariant case mapping rather than full Unicode case folding. Both belong with the inline parser.
- **Allocations.** "0 bytes" holds for appends that extend an open block whose buffer has room (tests: `MarkdownAllocationTests`). Opening a block, closing one, and growing a buffer allocate. NativeAOT was checked once by publishing a small app against the project; CI does not publish it yet.

## Notes (2026-12-24)

- `MarkdownSpecTests` has a second test that compares the block tags and code text of 584 examples, whatever inline syntax their paragraphs hold. The 71 left out hold HTML blocks or raw HTML; the first test still covers those without inline syntax.
- `MarkdownAllocationTests` now also covers tokens that end no line, a mixed token stream in a list item, and reading `Content` and `PendingText`.
- `Text` on an open block still allocates a string each call; callers that stream should read `Content`.
- Run on Linux only: nothing here depends on Windows fonts, but CI on Windows has not run yet.
