# Rich text editing: the Rich Text Box, the rich Chat Composer, the Document Editor and the Formatting Toolbar

Status: ready-for-agent

Grilled with the author on 2026-11-28 in two rounds; every recommendation was accepted. This is category 12 of the Component categories in the components spec's Further Notes. It builds on the core framework spec (Text editing: IME bridge, caret, clipboard; Commands; Automation), ADR-0020 (HarfBuzz), the components spec (Text Box, Popover, Toolbar), the markdown spec (parser and block renderers), the code-and-text-views spec (Find and Replace Bar, `ISyntaxHighlighter`), the advanced-inputs spec (Autocomplete), the identity-and-reactions spec (Emoji Picker), the collections-and-boards spec (Drag Payload, Reorderable) and the viewers-and-canvas spec (Undo Stack).

## Problem Statement

Chat apps, issue trackers, note apps, email clients, wikis and CMS tools all let users write formatted text: bold and links in a comment, mentions and slash commands in a chat message, headings, lists, tables and images in a long document. Gooey's Text Box handles plain text only, and the Chat Composer left rich text, mentions and slash commands out of scope. Without a shared engine, each app would build its own document model, its own paste cleanup and its own undo, and a message would look different while it is written than after it is sent.

## Solution

One engine in a new `Gooey.RichText` package, with three presets:

- **Rich Text Box**: a field-sized rich text editor.
- **Rich Chat Composer mode**: the Chat Composer with Atom Nodes for mentions, emoji and embeds, and Inline Menus for mentions, emoji and slash commands.
- **Document Editor**: a long-document editor with virtualized blocks, tables, images, block drag handles and an outline.

Plus the **Formatting Toolbar** and **Inline Menus** (mention, emoji and slash pickers built on the Autocomplete list).

The document is a **Schema**-based block tree, edited only through invertible **Steps**. Markdown and HTML are import and export formats. Blocks draw with the same renderers as the Markdown View, so a message looks the same while it is written and after it is sent.

## Stages

| Stage | Starts after | Delivers |
| --- | --- | --- |
| 1. Engine and Rich Text Box | core Text editing, components Waves 1 to 3, viewers-and-canvas ticket 05 (Undo Stack), markdown ticket 05 (block renderers) | Schema, Steps, Text and Node Selection, Marks, paragraphs, headings, lists, quotes, code blocks, links, Input Rules, IME, `ISpellChecker`, the `text.*` Commands, the Formatting Toolbar, Markdown and HTML import and export, sanitized paste, Automation |
| 2. Rich Chat Composer | Stage 1, chat-list Stage 1, advanced-inputs Autocomplete, identity-and-reactions Emoji Picker | Atom Nodes, Inline Menus, `IAssetStore` image paste and drop |
| 3. Document Editor | Stage 2, collections-and-boards Stage 1 | Block virtualization, tables with Cell Selection, images, block drag handles (Reorderable), outline, the Find and Replace Bar |
| 4. Collaboration seam | Stage 3 | `IDocumentSync` (operational transformation over Steps), remote cursors and selections |

A CRDT adapter for `IDocumentSync` belongs to `docs/specs/collaboration/spec.md` (Stage 3).

Tickets are written for Stage 1 only.

## User Stories

### Writing

1. As a user, I want to make text bold, italic, code or a link with shortcuts or a toolbar, so that I format as I write.
2. As a user, I want headings, bulleted, numbered and task lists, quotes and code blocks, so that I structure what I write.
3. As a user, I want typing `# `, `- `, `> ` or `**bold**` to format as I type, so that I write formatted text without leaving the keyboard.
4. As a user, I want Ctrl+Z right after an automatic format to undo only the format, so that a shortcut never eats my text.
5. As a user writing Chinese, Japanese or Korean, I want IME input to work everywhere in the editor, so that I write in my language.
6. As a user, I want misspelled words underlined with suggestions, so that I fix typos.
7. As a user writing Arabic or Hebrew, I want each paragraph to take its own direction, so that mixed-language documents read correctly.

### Paste and import

8. As a user, I want pasting from Word, Google Docs or a web page to keep headings, lists, links and emphasis and drop the rest, so that pasted text fits my document.
9. As a user, I want pasted Markdown to become formatted text, and Ctrl+Shift+V to paste plain text, so that I choose what I get.
10. As an app developer, I want to load and save documents as Markdown or HTML, so that I store them in the formats my backend uses.

### Chat and documents (Stages 2 and 3)

11. As a chat user, I want `@` to suggest people, `:` to suggest emoji and `/` to suggest commands, so that I mention, react and act without leaving the composer.
12. As a user, I want a mention to delete and move as one unit, so that I never leave half a name behind.
13. As a user, I want to paste or drop images into a message or document, so that I share screenshots quickly.
14. As a writer, I want tables, images, a block drag handle and an outline in long documents, so that I organize them.
15. As a writer, I want a 10,000-block document to stay as fast as a short one, so that long documents never lag.

### Agents, accessibility, contributors and performance

16. As a screen reader user, I want formatting announced, so that I know what is bold, a heading or a link.
17. As an Agent author, I want to read the document as Markdown or a JSON tree and edit it with Commands or Steps, so that my Agent edits structure, not pixels.
18. As a user, I want an Agent's edit to undo in one step, labeled with the Agent's name, so that I stay in control.
19. As an app developer, I want to replace the Schema, the Input Rules, the spell checker, the asset store and the sync, so that the editor fits my product.
20. As a contributor, I want Steps tested by applying and inverting them, and paste tested on hostile HTML, so that the engine is verified without rendering.
21. As a user, I want typing to stay smooth at 0 bytes allocated per frame, so that writing never stutters.

## Implementation Decisions

### Package

- `Gooey.RichText` depends on `Gooey.Markdown` (ADR-0021). Apps that only need a Text Box do not pay for the engine, the Schema or the HTML sanitizer.

### Document model

- A **Schema** declares node types (paragraph, heading, list, list item, quote, code block, and later table and image) with their allowed content, and **Marks** (bold, italic, underline, strikethrough, code, link) with the nodes they apply to. Apps can extend or replace the Schema.
- The document is an immutable block tree. Each position between characters and nodes is an integer.
- Every change is a **Step**: an invertible edit (replace a range, add or remove a Mark, change a node's attributes) with a position map that moves positions across it.
- Steps are grouped into a Transaction on the Undo Stack (`docs/specs/viewers-and-canvas/spec.md`). The Undo Stack coalesces typing.
- A document that does not match its Schema cannot be built; a Step that would break the Schema fails.

### Atom Nodes (Stage 2)

- An **Atom Node** is an inline or block node that the caret treats as one unit: a mention, an emoji, an embed. It has a typed payload (a user ID, an issue key) and an app-registered renderer.
- Atom Nodes cross Automation as structured values, not display text.

### Rendering

- Blocks draw with the Markdown View's block renderers (`docs/specs/markdown/spec.md`), plus a caret and selection layer. Reading and editing share one rendering path and one set of golden images.
- Code blocks highlight through `ISyntaxHighlighter` (`docs/specs/code-and-text-views/spec.md`).
- In the Document Editor, only visible blocks are laid out.

### Selection

- **Text Selection**: an anchor and a head, as integer positions.
- **Node Selection**: one Atom Node, image or whole block.
- **Cell Selection** (Stage 3): a rectangle of table cells.
- No multiple carets; the Code Editor has them.
- Each block resolves its direction: `auto` from its first strong character, or an explicit `dir` attribute. The caret moves visually by default, logically as an option.

### Input

- **Input Rules** are a public registry of patterns that turn typed text into structure: `# ` to a heading, `- ` and `1. ` to lists, `> ` to a quote, three backticks to a code block, `**x**` and `_x_` to Marks. Each rule is its own Undo Stack entry.
- During IME composition, the composed text shows in place but is not a Step; it becomes one Step on commit.
- Spell checking goes through a public `ISpellChecker` Strategy. The Windows default uses the system spell checker, and the Text Box can use the same Strategy.
- Clipboard, caret and the IME bridge come from the core Text editing milestone.

### Commands and the Formatting Toolbar

- Every formatting action is a Command (ADR-0010): `text.toggleBold`, `text.toggleItalic`, `text.toggleCode`, `text.insertLink`, `text.setHeading`, `text.toggleList`, `text.toggleQuote`, `text.setCodeBlock` and so on.
- Shortcuts, the Formatting Toolbar and Agents call the same Commands.
- The toolbar's active and disabled states come from each Command's `CanExecute` at the current selection. The toolbar is built on the Toolbar of the commands-and-menus spec.

### Paste, import and export

- HTML from Word, Google Docs and browsers is sanitized into the Schema: unknown nodes become paragraphs, unknown Marks are dropped, and scripts, styles and event attributes never survive.
- Plain text that looks like Markdown is parsed with the Markdown parser. Ctrl+Shift+V pastes plain text.
- Markdown and HTML import and export are public APIs. Export to Markdown writes CommonMark with GFM extensions.
- Images (Stage 2) arrive as a Drag Payload (`docs/specs/collections-and-boards/spec.md`) or from the clipboard and go to an app-supplied `IAssetStore` Strategy.

### Collaboration seam (Stage 4)

- `IDocumentSync` sends local Steps and receives remote ones; the position maps rebase them (operational transformation). Remote cursors and selections show with the user's name and color.

### Automation and Agents

- The editor exposes the UIA Text pattern with formatting attributes (bold, italic, heading level, link), so screen readers announce formatting.
- Agents read the document as Markdown or as a JSON node tree that follows the Schema.
- Agents write through the `text.*` Commands, or with `richtext.applySteps` for structured edits. An Agent's Steps form one Undo Stack entry labeled with the Agent's name.

### Glossary

- `CONTEXT.md` gains a Rich text section with Schema, Mark, Step, Atom Node, Text Selection, Node Selection, Cell Selection, Input Rule, Inline Menu, Rich Text Box, Document Editor and Formatting Toolbar.

## Testing Decisions

- **A good test exercises behavior through the public API and asserts on what a user, app or Agent can observe**: the document tree, exported Markdown and HTML, the selection, the undo history, drawn pixels, Automation values and allocations.
- **Step tests**: applying a Step and then its inverse restores the document; position maps are correct across Step sequences; the Schema rejects invalid documents and Steps. Property tests apply random Step sequences.
- **Round-trip tests**: Markdown to document to Markdown on the CommonMark and GFM examples, and HTML to document to HTML.
- **Paste tests** on samples from Word, Google Docs and browsers, and on hostile HTML: scripts, event attributes, nesting 1,000 levels deep and malformed tables.
- **Scripted Input Events**, including IME composition, Input Rules and undo right after a rule.
- **Fakes through public Strategies**: `ISpellChecker` and, from Stage 2, `IAssetStore`.
- **The headless window in `Gooey.Testing`**, with Automation assertions on Text pattern attributes and the Agent reads, and golden images (WARP) of formatted text, the caret and selection, and the Formatting Toolbar states, at each Density, light, dark, high contrast, and right-to-left including mixed-direction lists.
- **Scenarios** (ADR-0012), each at a p99 frame time under 8 ms and 0 bytes allocated per frame after warm-up:
  - Typing at 20 keys per second at the end of a 500-paragraph Rich Text Box that contains nested lists and code blocks.
  - Pasting a 1 MB HTML page, with sanitizing measured separately under 100 ms.
  - Stage 3: typing and scrolling in a 10,000-block document.
- **No test-only hooks.**

## Out of Scope

- The CRDT adapter for `IDocumentSync`: `docs/specs/collaboration/spec.md`, Stage 3.
- Comments anchored to ranges: `docs/specs/collaboration/spec.md`, Stage 1.
- Page layout, printing, and Word `.docx` import and export.
- Multiple carets in rich text.
- A Markdown source editor with live preview: the Code Editor with Markdown highlighting covers it.

## Further Notes

- Stage 1 is ticketed under `issues/`; later stages are ticketed when they become next.
- The `Gooey.RichText` package is noted in ADR-0021.
