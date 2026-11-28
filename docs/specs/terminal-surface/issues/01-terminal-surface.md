# Build the Terminal Surface package

Status: needs-triage
Type: task
Blocked by: core-framework M4 (renderer, glyph atlas and text shaping from M1, input from M4) and core-framework 06 (Command registry)

Build `Gooey.Terminal` as described in `../spec.md`, in the order its decisions set: the Terminal Surface (cell grid, colors, attributes, emoji and symbols), then the Console (command system with both syntaxes), then the Shell Host (escape sequences, ConPTY, Kitty graphics, then Sixel). Split into one issue per layer when work starts.

## Done when

- The Terminal Surface and the Console are built; the Shell Host has its own issue.
- A Terminal Surface Scenario (streaming output and scrolling a 100,000-line scrollback) meets 0 bytes per frame, and its throughput and latency are compared with Windows Terminal, Alacritty and WezTerm on the reference machine.
