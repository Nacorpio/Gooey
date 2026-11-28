# 01: Settings schema generator tracer

Status: ready-for-agent
Type: task
Blocked by: core-framework M2 (Signals), not yet ticketed

**What to build:** an app declares settings as a typed record with attributes and reads each setting as a Signal.

- [ ] A source generator turns a settings record into a schema: key, type, default, range, category, description, keywords, restart needed and risk.
- [ ] Each setting reads as a Signal; a change updates only what depends on it.
- [ ] Keys are public contract (ADR-0023) and are checked for uniqueness at build time.
- [ ] The generator reports an error for a setting marked as a secret, and for any setting whose name looks like a key, token or password.
- [ ] Generator tests cover the schema and each error; the generated code is NativeAOT-compatible with no reflection.
