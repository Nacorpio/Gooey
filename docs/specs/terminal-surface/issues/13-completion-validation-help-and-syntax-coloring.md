# 13: Completion, validation, help and syntax coloring

Status: ready-for-agent
Type: task
Blocked by: 11

**What to build:** the Console helps the user type: Tab completes Command names and arguments, mistakes show while typing, help comes from the Command's documentation, and the input line is colored by meaning.

- [ ] Tab completes Command names, aliases, parameter names and enum values from the generated schema.
- [ ] Validation runs as the user types and marks invalid arguments before the line runs.
- [ ] Help for a Command shows its description, parameters and Command Risk from its XML documentation.
- [ ] The input line is colored by token kind (Command, parameter, value, error).
- [ ] Completion and validation are replaceable strategies.
- [ ] Tests cover completion, validation, help and coloring through the headless window.
