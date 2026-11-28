# Code and text views: the text buffer, the Code Editor, and the Diff, Log, Hex and JSON viewers

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 11 of the Component categories in the components spec's Further Notes. It also defines the text buffer, the syntax highlighter seam and the Find and Replace bar that the Markdown View and the Rich Text Box (category 12) share. It builds on the core framework spec (Text editing: IME bridge, caret, selection model, clipboard), ADR-0020 (HarfBuzz), the components spec (Text Box, Popover), the data-views spec (Tree Grid), the advanced-inputs spec (Autocomplete), the viewers-and-canvas spec (Undo Stack, minimap), the agents spec (Proposed Changes Card) and the markdown spec (highlighter research).

## Problem Statement

IDEs, database tools, admin consoles, log analyzers, API clients, configuration editors and AI coding assistants all show and edit code, compare versions, follow logs, inspect bytes and browse JSON. Gooey's Text Box handles plain text in a field, but nothing handles a 100,000-line file, a 1 MB minified line, a gigabyte log, multiple cursors, syntax colors, a diff or a language server. Each app would otherwise build its own buffer, its own line cache and its own find bar, and the Markdown View's code blocks would highlight differently from the editor next to them.

## Solution

- A **Text Buffer**: a piece tree of UTF-16 text with a line index, producing immutable **Snapshots** that worker threads read while the user types.
- A **Text View** engine: virtualized lines, cached shaped lines, chunked long lines, a gutter, decorations, folding and word wrap.
- Presets and viewers in a new `Gooey.Code` package:
  - **Code Editor**: the editable Text View, with multiple cursors, auto-indent, brackets, folding, sticky scroll and a minimap.
  - **Diff Viewer**: side by side or inline, with character-level changes.
  - **Log Viewer**: an append-only stream with levels, filters and follow-tail.
  - **Hex Viewer**: offset, hex and text columns with a data inspector.
  - **JSON Viewer**: a Tree Grid over JSON with a raw mode.
- A **Syntax Highlighter** seam (`ISyntaxHighlighter`) shared with Markdown code blocks, and a **Language Service** seam (`ILanguageService`) with an LSP client later.
- A **Find and Replace Bar** shared by every text Component.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Buffer and Code Editor | core Text editing, components Wave 2, viewers-and-canvas ticket 05 (Undo Stack) | Piece tree and Snapshots, Text View, Code Editor editing, multiple cursors, `ISyntaxHighlighter` with a plain highlighter, the Find and Replace Bar, folding, Go to Line, sticky scroll, minimap, large files, Automation |
| 2. Diff and Log | Stage 1 | `IDiffAlgorithm`, Diff Viewer, `ILogSource`, Log Viewer |
| 3. Hex and JSON | Stage 1, data-views Tree Grid | Hex Viewer, JSON Viewer |
| 4. Real highlighting | Stage 1, the answer to markdown ticket 04 | The default highlighter, folding by syntax, Markdown code blocks on `ISyntaxHighlighter` |
| 5. Language services | Stage 4, advanced-inputs Autocomplete | Completion, hover, diagnostics and Code Actions through `ILanguageService`, and `Gooey.Code.Lsp` |

Later: a three-way merge editor, snippets, inline completions (ghost text), Vim and Emacs keys, and Hex editing. The Settings Page's Raw JSON view (settings-and-preferences Stage 4) needs Stage 1.

Tickets are written for Stage 1 only.

## User Stories

### Buffer and Text View

1. As an app developer, I want a text buffer that edits large files quickly and gives worker threads a consistent copy, so that highlighting and search never block typing.
2. As a user, I want files with 100,000 lines to scroll and edit smoothly, so that size never slows me down.
3. As a user, I want a minified file with a 1 MB line to stay usable, so that one bad file does not freeze the app.
4. As a user, I want to open a 1 GB file at once, read-only, so that I can inspect huge files.
5. As a user, I want line numbers, word wrap, visible whitespace and ligatures as I choose, so that code looks the way I like.

### Code Editor

6. As a user, I want auto-indent, bracket matching and closing, comment toggling, and moving and duplicating lines, so that editing code is fast.
7. As a user, I want multiple cursors and column selection, so that I change many places at once.
8. As a user, I want folding, Go to Line, a sticky header for the current scope and a minimap, so that I find my way in long files.
9. As a user, I want the shortcuts I know from VS Code, and to rebind them, so that I am productive at once.
10. As a user, I want typing to undo in sensible steps, so that undo does not take back one letter at a time.
11. As a user, I want IME input to work in the editor, so that I can write comments in any language.

### Highlighting and language services

12. As a user, I want syntax colors that follow my Theme, so that code is readable in light, dark and high contrast.
13. As an app developer, I want code blocks in Markdown and the editor to highlight the same way, so that my app is consistent.
14. As a user, I want completion, hover information, error squiggles and quick fixes, so that the editor helps me write correct code.
15. As an app developer, I want to plug in my own language service or a Language Server, so that my language gets full support.

### Find and Replace

16. As a user, I want to find with case, whole-word and regular-expression options, within a selection, and replace all in one undo step, so that bulk changes are safe.

### Diff, Log, Hex and JSON

17. As a user, I want to compare two versions side by side or inline, with changed characters marked and unchanged parts folded, so that I review changes quickly.
18. As a user, I want to follow a fast log, filter it by level and text, and stop following when I scroll up, so that I find what matters.
19. As a user, I want to inspect a binary file as hex and text and read the selected bytes as numbers, so that I understand file formats.
20. As a user, I want to browse large JSON as a tree, search it and copy a path or a value, so that I find data in big responses.

### Agents, contributors and performance

21. As an Agent author, I want to read text and apply edits through Automation and Commands, so that my Agent edits code like a user.
22. As a user, I want an Agent's edits marked in the undo history, and shown as a preview first when the app asks for it, so that I stay in control.
23. As a contributor, I want property tests for the buffer and fakes for every Strategy, so that text handling is verified thoroughly.
24. As an app developer, I want typing in a 100,000-line file to cost 0 bytes per keystroke and keep frames under 8 ms, so that the editor feels instant.

## Implementation Decisions

### Packages

- `Gooey.Components` holds the Text Buffer, `ISyntaxHighlighter` and the Find and Replace Bar, because the Markdown View and the Rich Text Box need them.
- **`Gooey.Code`** (new) holds the Text View, the Code Editor and the Diff, Log, Hex and JSON viewers.
- **`Gooey.Code.Lsp`** (new, Stage 5) holds the Language Server Protocol client. ADR-0021 gets a note for both packages.

### Text Buffer

- A piece tree: a balanced piece table of UTF-16 text with a line index.
- Every edit produces an immutable **Snapshot** cheaply; highlighting, search and language services read Snapshots on worker threads.
- Edits go through the Undo Stack (`docs/specs/viewers-and-canvas/spec.md`); typing coalesces.

### Text View

- Lines are virtualized; only visible lines are shaped.
- Shaped lines are cached by the line's content hash and style runs.
- Long lines are shaped in chunks of a fixed length (a Token) at safe break points and are virtualized horizontally.
- A monospace fast path skips per-glyph advance lookups when the font is monospaced and no ligatures apply.
- A gutter with line numbers and marks, decorations (squiggles, highlights, inline text), folding and word wrap. Whitespace and tabs can be drawn; tab size, wrapping, line height and ligatures are settings.
- Selection, caret, IME and clipboard come from the core Text editing milestone.

### Code Editor

- Multiple cursors (Ctrl+click, Ctrl+D), column selection (Alt+drag), auto-indent, bracket matching and auto-closing, comment toggling, moving and duplicating lines, Go to Line, folding by indentation (by syntax once the highlighter gives structure), a sticky scroll header, a minimap, and Read-only and Overwrite modes.
- Every action is a Command with a VS Code-compatible default binding, rebindable in the Key Binding Editor (`docs/specs/settings-and-preferences/spec.md`).

### Syntax highlighting

- `ISyntaxHighlighter` is a public Strategy: incremental, running on worker threads against Snapshots, returning token spans that map to syntax color Tokens in the Theme.
- The Code Editor and Markdown code blocks share it.
- The default is chosen by markdown ticket 04, which adds tree-sitter as a third option beside an own grammar-based highlighter and TextMate grammars. Until then, a plain highlighter (keywords, strings, comments, numbers) serves Stage 1.

### Language services (Stage 5)

- `ILanguageService` is a public Strategy for completion, hover, diagnostics, go to definition, formatting and Code Actions.
- The editor ships the UI: a completion popup on the Autocomplete list (`docs/specs/advanced-inputs/spec.md`), hover in a Popover, squiggles and gutter marks, and a Code Action lightbulb.
- `Gooey.Code.Lsp` adapts Language Servers to `ILanguageService`; apps can embed their own service without LSP.

### Find and Replace Bar

- Case, whole word and regular expressions; search within the selection; all matches highlighted; Replace all as one undo step.
- Shared by the Code Editor, the Markdown View (`docs/specs/markdown/spec.md`) and the Rich Text Box.

### Diff Viewer (Stage 2)

- Line diffs by Myers with a histogram heuristic, and character diffs inside changed lines, on a worker thread behind a public `IDiffAlgorithm` Strategy.
- Side by side with synced scrolling, or inline; unchanged regions collapse with "show more"; an overview ruler; next and previous change as Commands; ignore whitespace and line endings.
- A three-way merge editor comes later. The Image Diff View (`docs/specs/review-and-inspection/spec.md`) is the image counterpart.

### Log Viewer (Stage 2)

- Lines arrive through a public `ILogSource` Strategy, batched per frame.
- Memory is bounded: a ring of N lines (a Token) or a file-backed window.
- Columns for time, level and source from a public line parser; ANSI colors as in the terminal-surface spec.
- Level filter, text and regular-expression filter, follow-tail that pauses when the user scrolls up, bookmarks and jump to time.

### Hex Viewer (Stage 3)

- Offset, hex and text columns, with bytes per row configurable and selection linked across columns.
- A data inspector shows the selected bytes as integers and floats, little and big endian.
- Files of any size, through a memory-mapped window. Editing comes later.

### JSON Viewer (Stage 3)

- A Tree Grid (`docs/specs/data-views/spec.md`) with key, value and type columns, lazy expansion and search.
- Copy the path (as JSONPath or a C# accessor) or the value.
- A raw mode in the Code Editor, toggled with the tree.
- Large documents (over 100 MB) parse as a stream through `Utf8JsonReader`.

### Large files

- Files up to 1 GB open read-only at once: the piece tree loads in chunks and the line index builds in the background with progress.
- Highlighting turns off above a size Token (50 MB by default).
- Editing is allowed up to a second Token (200 MB by default); above it the file opens read-only with an Info Bar explaining why.

### Automation and Agents

- The Text View exposes the Text pattern with ranges and the caret; diagnostics are annotations.
- Commands with generated schemas (ADR-0010): `code.applyEdits` (ranges and new text), `code.find`, `code.goToLine` and `code.format`.
- Agent edits land on the Undo Stack with the Agent Badge. When the app asks for it, `code.applyEdits` shows a preview in a Proposed Changes Card (`docs/specs/agents/spec.md`) first.

### Glossary

- `CONTEXT.md` gains a Code and text section with Text Buffer, Snapshot, Text View, Code Editor, Syntax Highlighter, Find and Replace Bar, Diff Viewer, Log Viewer, Hex Viewer, JSON Viewer and Language Service.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: buffer text, Snapshots, drawn lines, the caret and selection, the undo history, Automation values and allocations.
- **Buffer property tests**: random edit sequences applied to the piece tree and to a reference string must agree; Snapshots must not change after later edits.
- **Fakes through public Strategies**: `ISyntaxHighlighter`, `ILogSource`, `ILanguageService` and `IDiffAlgorithm`.
- **Diff fixture pairs** with known results.
- **Scripted Input Events**, including IME composition, multiple cursors and column selection.
- **The headless window in `Gooey.Testing`**, with Text pattern assertions and golden images (WARP) of the gutter, folding, squiggles, the minimap, sticky scroll and the find bar, at each Density, light, dark, high contrast, and right-to-left in the find bar and comments.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame or keystroke after warm-up:
  - Typing in a 100,000-line file with highlighting on.
  - Scrolling a 1 GB file opened read-only, with the first screen in under 300 ms.
  - Scrolling across a single 1 MB line.
  - Stage 2: the Log Viewer appending 100,000 lines per second with follow-tail.
  - Stage 2: a diff of two 100,000-line files in under 200 ms off the UI thread.
- **No test-only hooks.**

## Out of Scope

- A full IDE: projects, debugging and build integration belong to apps.
- Rich text formatting: category 12, `docs/specs/rich-text-editing/spec.md`. The Rich Text Box reuses the Find and Replace Bar and `ISyntaxHighlighter`, but stores its document as a Schema block tree, not in the Text Buffer.
- A three-way merge editor, snippets, ghost text, Vim and Emacs keys, and Hex editing in the first versions.

## Further Notes

- Stage 1 is ticketed under `issues/`; later stages are ticketed when they become next.
- Markdown ticket 04 decides the default highlighter for this spec and the markdown spec.
- Comments on code ranges (`docs/specs/collaboration/spec.md`) draw as decorations on the Text View and map through Text Buffer edits.
