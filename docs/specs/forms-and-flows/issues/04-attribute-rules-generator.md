# 04: The attribute rules generator

Status: ready-for-agent
Type: task
Blocked by: 02, and core-framework 01 (solution builds, tests and publishes in CI)

**What to build:** apps declare validation rules as attributes on their record and get Validators compiled at build time, without reflection.

- [ ] A source generator in `Gooey.Generators` compiles rule attributes (required, length, range, pattern, custom) into Validators.
- [ ] Generated Validators work under NativeAOT and allocate nothing when a value is valid.
- [ ] Invalid attribute use is reported as a compiler diagnostic.
- [ ] Snapshot tests check the generated code and the diagnostics, and a published NativeAOT test app validates a generated Form.
