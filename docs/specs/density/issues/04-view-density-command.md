# 04: The view.density Command, persisted per user

Status: ready-for-agent
Type: task
Blocked by: 02, and core-framework 06 (Command registry)

**What to build:** a user changes Density through a ready-made Command, the choice survives a restart, and Agents can list and change Density like any other Command (ADR-0010).

- [ ] A `view.density` Command lists every registered Density and sets one, with a safe Command Risk.
- [ ] The chosen Density is stored per user through a replaceable settings store, and restored at startup.
- [ ] A stored name that is no longer registered falls back to normal and is reported.
- [ ] Density names are treated as public contract: a renamed Density can declare its old name, which still resolves (ADR-0023).
- [ ] Tests invoke the Command, restart with a stored choice, and resolve an old name.
