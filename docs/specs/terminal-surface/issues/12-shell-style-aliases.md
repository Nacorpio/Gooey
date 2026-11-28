# 12: Shell-style aliases

Status: ready-for-agent
Type: task
Blocked by: 11

**What to build:** a Command declares a shell-style alias, and the user types it with positional arguments and flags, such as `send --to team "hello"`. Both syntaxes parse into the same typed Command record (decision 2 of the spec).

- [ ] Commands declare aliases with positional parameters and flags, and the source generator checks that each maps to a parameter.
- [ ] An alias line parses into the same Command record as the named form, so help, completion and Command Risk work identically.
- [ ] Quoting and escaping follow common shell rules.
- [ ] Conflicting aliases are reported at compile time.
- [ ] Tests parse both forms of the same Command and check the records are equal.
