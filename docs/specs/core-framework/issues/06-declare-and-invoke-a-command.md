# 06: Declare a Command and invoke it by name

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an app declares a Command as a record, registers a handler, and invokes it by its name; a source generator produces the registry entry and the handler binding without reflection (ADR-0010). Key Bindings, menus, the palette, tests and Agents all use this registry later.

- [ ] A record marked as a Command, with a stable name, becomes an entry in the Command registry through the source generator.
- [ ] A handler is bound to the Command without reflection, and invoking the Command by name with its arguments runs the handler.
- [ ] A Command without a Command Risk is a compile error, with a diagnostic that names the record.
- [ ] Two Commands with the same name are a compile error.
- [ ] Generator tests check the generated output and each diagnostic; the smoke app invokes one Command under NativeAOT.
