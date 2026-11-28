# 10: Versioning and aliases

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** stored documents keep working after a Component or property is renamed.

- [ ] Each document carries a schema version.
- [ ] A Component author declares an alias for a renamed Component or property, and the generator records it.
- [ ] A document using an old name renders and adds a warning to the error list. Rewriting old names on read-back comes in Stage 4.
- [ ] A document with a newer schema version than the app knows is refused with an error.
- [ ] Generator tests cover an aliased Component and an aliased property.
