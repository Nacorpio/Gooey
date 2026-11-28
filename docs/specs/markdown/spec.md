# Markdown rendering

Requested by the author on 2026-11-28: "I'd also like to add a markdown renderer."

## What

A **Markdown View** Component that renders Markdown as native Gooey Elements (not HTML, not a web view). It is the default way chat and agentic apps show LLM output, so it must render text that is still streaming in, token by token, without re-laying out what is already on screen.

## Scope

- **CommonMark** in full, plus the **GitHub Flavored Markdown** extensions LLMs actually produce: tables, task lists, strikethrough, autolinks, and footnotes.
- **Code blocks with syntax highlighting**, a copy button and a language label; highlighting runs off the UI thread and is cached per block.
- **Math** (`$...$` and `$$...$$`, LaTeX subset) and **Mermaid diagrams** as optional Extensions, because both are common in LLM answers and both are large.
- **Images** through the Animated Image Component and SVG through `Gooey.Vector` (`docs/specs/animated-images/spec.md`), so GIFs and SVG in Markdown work the same as elsewhere.
- **Links** are Commands (`link.open`, ADR-0010) with the app deciding what opening means; raw HTML in Markdown is not rendered by default, for safety, and can be shown as text.
- Selection and copy across blocks, find in page, and the Automation Tree exposes headings, lists, tables and links with their roles (ADR-0008).

## Design

- **Incremental parsing for streaming.** The parser keeps its state between appends, and only the last, still-open block is re-parsed when tokens arrive; closed blocks become immutable Elements. One streamed token reshapes one paragraph, matching the Agent-streaming Scenario budget of ADR-0012 ("no full-message relayout").
- **Blocks are Elements in the Element store** (ADR-0003, accepted), so a Chat List of 100,000 Markdown messages virtualizes like plain text ones.
- **Styling through Parts and Tokens**: every block kind (Heading 1 to 6, Paragraph, Code Block, Inline Code, Quote, Table, List Item, Link) is a Part, so a Theme restyles Markdown without CSS (ADR-0014, ADR-0019).
- **Extensible**: the parser accepts extension syntaxes, and each block kind's renderer can be replaced, so an app can render, for example, its own `@mention` or tool-call blocks (Strategy pattern, see `docs/humans/09-extending-gooey.md`).
- **Our own parser** rather than a dependency, because none of the common .NET Markdown libraries is built to parse incrementally for streaming, and NativeAOT plus zero allocations per frame are easier to guarantee in our own code. Markdig is the reference for correctness; the CommonMark spec tests are the test suite.

## Scenario budgets (ADR-0012)

- Stream a 5,000-word Markdown answer with code blocks and a table at 100 tokens per second: p99 frame time within budget, 0 bytes allocated per frame between token arrivals, and no relayout of closed blocks.
- Scroll a Chat List of 100,000 Markdown messages: the same budget as plain messages.

## Tickets and what comes later (2026-11-28)

Ticketed under `issues/`, as package `Gooey.Markdown`: the incremental parser (blocks, inlines, GFM extensions), a research ticket that answers the highlighter question, the Markdown View with streaming, tables, code blocks, links, extensions, Theme Parts, images, selection and find, Automation Tree roles, and the 100,000-message Scenario.

Ticketed when they become next: the math Extension and the Mermaid Extension (each its own package), and SVG in Markdown (after vector Stage 2, `docs/specs/vector/spec.md`). Markdown editing is not ticketed until the open question below is answered.

Note (2026-11-28): the Rich Text Box and the Document Editor of `docs/specs/rich-text-editing/spec.md` draw their blocks with the Markdown View's block renderers (ticket 05) and import and export through this parser. This answers the first open question for formatted editing; a Markdown source editor with live preview is not planned.

## Open questions

- Is Markdown editing (a Markdown-aware text editor with live preview) also wanted, or only rendering?
- Which syntax highlighter: our own grammar-based one, TextMate grammars, or tree-sitter? Ticket 04 answers it for this spec and for the Code Editor, behind the shared `ISyntaxHighlighter` of `docs/specs/code-and-text-views/spec.md`.
- Package: part of the core package, or `Gooey.Markdown` with math and Mermaid as further packages?
