# Terminal Surface: a high-performance console package

Requested by the author on 2026-11-28.

## What

A separate package, working name `Gooey.Terminal` (ADR-0021 package split), that provides a **Terminal Surface** Component: a high-performance character-grid console for Gooey apps, with a command system, colors, emoji and special symbols, and possibly inline images. Typical uses: an in-app developer or admin console, a REPL, an Agent's tool-output view, log viewers, and game consoles.

## Why it fits Gooey well

A terminal is a grid of cells, which is the best case for Gooey's renderer and storage design: each cell is a struct in an array (ADR-0003) and draws as one glyph quad from the glyph atlas (ADR-0002). The Chat List spike measured this kind of renderer at 0 bytes per frame with clearly less work per frame than SkiaSharp (`docs/specs/architecture-spikes/issues/01-chat-list-spike.md`). It also serves the density principle in `AGENTS.md`: a terminal is the densest text UI there is.

## Features

### Surface and rendering

- Cell grid stored as structs of arrays: code point or grapheme index, foreground and background color, attributes (bold, italic, underline styles, strikethrough, inverse, dim, blink).
- Scrollback in a ring buffer with a configurable limit, so long sessions do not grow memory without bound and never allocate per line.
- Damage tracking per row: only changed rows are re-recorded, and an idle terminal draws nothing (ADR-0007).
- Selection, copy, search in scrollback, clickable links, and resize with reflow.

### Text, emoji and symbols

- Shaping with HarfBuzz (ADR-0020) for ligatures in programming fonts and for complex scripts; correct cell widths for wide East Asian characters and grapheme clusters.
- Color emoji from the system emoji font (COLR/CPAL and bitmap formats), which needs an RGBA atlas page beside the coverage atlas.
- Font fallback chains for symbols: box drawing and block elements drawn by the renderer itself for pixel-perfect lines, plus Powerline and Nerd Font symbols when installed.

### Colors

- 16 ANSI colors, the 256-color palette and 24-bit true color.
- The 16 base colors are Tokens, so a Theme sets the terminal palette (ADR-0014).

### Command system

- Commands typed in the terminal are Gooey Commands (ADR-0010): typed parameters, help text from XML documentation, completion and validation from the generated schema, and Command Risk with confirmation. A command the user can type is therefore also a tool an Agent can call.
- Line editing, history, tab completion and syntax coloring of the input line.
- Output can be plain text, styled spans, or rich blocks (tables, progress bars, trees) built from the same cell grid.

### Images (optional)

- Inline images through the Kitty graphics protocol and Sixel, drawn as textured quads over cells.

### Interoperability (optional)

- A VT and xterm escape sequence parser, so output from existing tools keeps its colors.
- A ConPTY backend on Windows (pseudo-terminals on macOS and Linux) to host real shell processes inside the Terminal Surface.

## Performance targets (to be measured as Scenarios, ADR-0012)

- 0 bytes allocated per frame while scrolling or while output streams in.
- Throughput: printing a large text file at least as fast as Windows Terminal, Alacritty and WezTerm on the same machine.
- Key press to presented frame latency at least as low as those terminals.
- Memory per scrollback line comparable to the best of them.

## Extensibility

- The command parser, the escape sequence handler, the cell renderer, link detection and image protocols are each a replaceable strategy, so apps and Extensions can add commands, protocols or custom cell renderers.

## Decisions (2026-11-28)

1. **Hosting real shells is the primary goal; an in-app console comes first.** Version 1 is the in-app console. The design must not block the shell host: the cell grid, the escape sequence parser and input encoding are written for a pseudo-terminal from the start, even though ConPTY is wired up later.
2. **Both command syntaxes.** Every Command can be typed by its registered name with named arguments (`message.send text:"hello"`), and Commands can also declare shell-style aliases with positional arguments and flags (`send --to team "hello"`). Both parse into the same typed Command record, so completion, help and Command Risk work identically.
3. **Three layers, decided by the agent as "whichever makes the most sense".** The shell host and the in-app console need the same grid but different input and output, so:
   - **Terminal Surface**: the low-level Component that draws the cell grid and scrollback, and handles selection, links, search and keyboard encoding. It knows nothing about commands or processes.
   - **Console**: a Component on top of the Terminal Surface for the in-app command system (line editing, history, completion, Command dispatch, rich output blocks).
   - **Shell Host**: a later Component on top of the same Terminal Surface that connects a pseudo-terminal (ConPTY on Windows) and the escape sequence parser.
4. **Images: decided by the agent, since the author did not have a preference.**
   - In the Console, images need no wire protocol: output blocks can contain image cells through the C# API.
   - For the Shell Host, support the **Kitty graphics protocol first**, because it carries full RGBA images without palette loss, can place, move and reuse an image by ID, and so matches the quality goal. Support **Sixel second** for compatibility, because more existing command-line tools emit it and Windows Terminal supports it; it is limited to a palette and must be resent to redraw.

## Tickets and what comes later (2026-11-28)

Version 1 is ticketed under `issues/`: the Terminal Surface (tickets 01 to 10), the Console (11 to 14), and a comparison with Windows Terminal, Alacritty and WezTerm (15). The escape sequence parser and keyboard encoding are in version 1 because decision 1 requires them to be written for a pseudo-terminal from the start.

The Shell Host is ticketed when it becomes next: a ConPTY backend on Windows, then the Kitty graphics protocol, then Sixel. The open questions below belong with it.

The Log Viewer (`docs/specs/code-and-text-views/spec.md`) draws ANSI colors the same way as the Terminal Surface.

## Open questions

- Which shells and tools must the Shell Host be tested against (PowerShell, cmd, bash in WSL, vim, tmux)?
- Is the Console's rich output (tables, trees, progress) also available to the Shell Host through custom escape sequences?
