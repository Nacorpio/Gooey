# 11: Console: line editing, history and Command dispatch

Status: ready-for-agent
Type: task
Blocked by: 05, core-framework 06 (Command registry), and core-framework 07 (Command parameter schemas)

**What to build:** a user types a registered Command's name with named arguments into the Console, such as `message.send text:"hello"`, and it runs (ADR-0010). The Console is the middle layer: a Component on top of the Terminal Surface for the in-app command system.

- [ ] The input line supports editing (cursor movement, word jumps, delete), and history across commands.
- [ ] A line with a registered name and named arguments parses into the typed Command record and invokes it.
- [ ] Unknown Commands and invalid arguments show a clear error with the reason.
- [ ] Command Risk asks for confirmation in the Console before a destructive Command runs.
- [ ] Command output appears as text in the surface.
- [ ] Tests type into the Console through the headless window and check the invoked Command and the output.
