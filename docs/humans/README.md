# Gooey for humans

These guides explain how Gooey works, with diagrams and code examples. They are written for people who want to understand the framework before they read its code. The precise decisions and their reasons are in the ADRs in `docs/adr/`, and the vocabulary is in `CONTEXT.md`. When a guide and an ADR disagree, the ADR wins.

> **Status.** Gooey's framework is partly built: Elements, Components, Signals, rendering, text, layout (stack, flexbox, positioning, scrolling and a virtualized list), Hot Reload and the performance gates of ADR-0012. These guides describe the design that the ADRs decide. Code examples marked "Planned API" are not built yet and will change; the others run. Each guide says which parts are built, measured or only planned.

Diagrams use [Mermaid](https://mermaid.js.org/), which GitHub, Visual Studio Code and most Markdown viewers render.

## Reading order

| Guide | What it explains |
| --- | --- |
| [01 Architecture overview](01-architecture-overview.md) | The layers and packages, and what happens in one frame |
| [02 Elements and Components](02-elements-and-components.md) | The Element tree, Components, Behaviors and Visuals, and how Elements are stored |
| [03 Rendering](03-rendering.md) | How a frame turns into GPU work: instanced quads, the glyph atlas, damage |
| [04 Input](04-input.md) | How an Input Event travels through Interceptors and Behaviors to a Command |
| [05 State and Signals](05-state-and-signals.md) | How app state reaches the screen without re-rendering trees |
| [06 Styling and Themes](06-styling-and-themes.md) | Tokens, Styles, Parts, Style Variants and Themes |
| [07 The frame loop](07-frame-loop.md) | On Demand and Continuous Render Modes, threads, and the zero-allocation rule |
| [08 Automation and Agents](08-automation-and-agents.md) | The Automation Tree, Commands as agent tools, and UI Documents |
| [09 Extending Gooey](09-extending-gooey.md) | Every place where you can replace or override Gooey's behavior |
| [10 Developer tools](10-developer-tools.md) | Hot Reload, the Inspector and its Property Grid, and the Element Reviewer |
| [11 Markdown parsing](11-markdown-parsing.md) | How the Markdown Parser reads streaming text and re-parses only the open block |
| [12 Built-in Components](12-built-in-components.md) | The Button, Icon, Icon Button, Toggle Button, Checkbox and Switch, and the public Behaviors Pressable, Hoverable, Toggleable and Focusable that they are made of |

## Three ideas to keep in mind

1. **Frames allocate nothing.** Every customization is resolved before a frame starts, so a steady frame allocates 0 bytes and the garbage collector stays idle (ADR-0005).
2. **Look and behavior are separate.** A Behavior handles input and never draws; a Visual draws and never handles input. You can replace either one without touching the other (ADR-0004).
3. **Everything a user can do, an Agent can do.** Commands, the Automation Tree and UI Documents make the app operable by programs through the same paths as by people (ADR-0008, ADR-0010, ADR-0013).
