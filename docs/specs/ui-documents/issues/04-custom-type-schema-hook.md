# 04: Schema hook for custom types

Status: ready-for-agent
Type: task
Blocked by: 01, core-framework 07 (Command parameter schemas)

**What to build:** one public hook through which an Extension declares a type's JSON schema and how its values are read from and written to JSON, without reflection. Both the Command parameter generator and the document generator use it.

- [ ] An Extension declares a type's schema and its JSON reader and writer once.
- [ ] A Command parameter and a Component property of that type both get the declared schema.
- [ ] A document value that does not match the declared schema becomes an error with a reason a model can act on.
- [ ] Works under NativeAOT.
- [ ] Generator tests use a sample custom type in both a Command and a Component.
- [ ] unitsnet-extension 04 then uses this hook for quantities only.
