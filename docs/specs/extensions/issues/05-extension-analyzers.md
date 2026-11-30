# 05: Analyzers for duplicates and InternalsVisibleTo

Status: ready-for-agent
Type: task
Blocked by: 04

**What to build:** analyzers that report at build time what ticket 04 would only catch at startup, and that keep built-in packages on the public API.

- [ ] When an app references two Extensions whose generated registrations share a Command id, the app's build reports it, naming both Extensions.
- [ ] A duplicate that only `Configure` creates is still caught at startup by ticket 04, and the analyzer does not report it.
- [ ] `InternalsVisibleTo` from core `Gooey` into any assembly that declares an `IExtension` is a build error (ADR-0004).
- [ ] Analyzer tests compile small in-memory projects and assert on each diagnostic.
