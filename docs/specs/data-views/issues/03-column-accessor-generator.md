# 03: The column accessor generator

Status: ready-for-agent
Type: task
Blocked by: 01, and core-framework 01 (solution builds, tests and publishes in CI)

**What to build:** an app marks its record type with attributes and gets column definitions generated at compile time, equal to hand-written ones.

- [ ] A source generator in `Gooey.Generators` emits column definitions from attributes on a record type: header, order, width, format and cell template.
- [ ] Generated accessors are `static` and allocation-free, and work under NativeAOT.
- [ ] The engine has no dependency on the generator; hand-written and generated columns can be mixed.
- [ ] Invalid attribute use is reported as a compiler diagnostic.
- [ ] Snapshot tests check the generated code, and a published NativeAOT test app shows a generated grid.
