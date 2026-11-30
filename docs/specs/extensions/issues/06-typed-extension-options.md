# 06: Typed Extension options

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an app configures an Extension through a typed options record.

- [ ] An Extension declares an options record with defaults; `AddExtension<T>(o => o with { ... })` changes them.
- [ ] `Register` reads the final options through `ExtensionContext`.
- [ ] An Extension without options exposes only `AddExtension<T>()`.
- [ ] When a dependency is added automatically, it uses its defaults unless the app also added it with options; adding it with options after it was added automatically is an error that says so.
