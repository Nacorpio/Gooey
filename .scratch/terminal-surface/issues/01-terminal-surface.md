# Build the Terminal Surface package

Status: needs-triage
Type: task
Blocked by: the core renderer and glyph atlas (ADR-0002), text shaping (ADR-0020), the Command registry (ADR-0010)

Build `Gooey.Terminal` as described in `../spec.md`, in the order its decisions set: the Terminal Surface (cell grid, colors, attributes, emoji and symbols), then the Console (command system with both syntaxes), then the Shell Host (escape sequences, ConPTY, Kitty graphics, then Sixel). Split into one issue per layer when work starts.

## Done when

- The Terminal Surface and the Console are built; the Shell Host has its own issue.
- A Terminal Surface Scenario (streaming output and scrolling a 100,000-line scrollback) meets 0 bytes per frame, and its throughput and latency are compared with Windows Terminal, Alacritty and WezTerm on the reference machine.
