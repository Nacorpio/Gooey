# 04: VT and xterm escape sequence parser

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** output from existing command-line tools keeps its colors and layout in the Terminal Surface. The parser is written now, for a pseudo-terminal, so the Shell Host later only wires up ConPTY (decision 1 of the spec).

- [ ] The parser drives the grid for SGR colors and attributes, cursor movement, erase, insert and delete, scroll regions, and the alternate screen.
- [ ] Unknown or malformed sequences are skipped without corrupting the grid.
- [ ] The parser is a replaceable strategy, so apps can add sequences.
- [ ] Parsing allocates 0 bytes in steady state.
- [ ] Tests replay recorded output from real tools and check the resulting grid.
