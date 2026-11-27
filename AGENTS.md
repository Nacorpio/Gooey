## Code style

Follow the style of the Silo project (`C:\Users\Black\source\repos\Silo`), with two deliberate differences, both enforced as build errors by `.editorconfig`:

- **Every member has an explicit access modifier, including `private`** (IDE0040). Silo omits `private`.
- **Private fields, instance and static, are `_camelCase`**, for example `private int _count;` and `private static readonly Lock _gate = new();` (IDE1006). Silo uses camelCase without a prefix.

Build settings live in `Directory.Build.props`: net11.0, latest C#, nullable on, implicit usings, warnings as errors, AOT-compatible, XML documentation generated.

### Source files

- File-scoped namespaces. `using` directives at the top, outside the namespace.
- Four-space indentation, no tabs, no `#region`.
- Prefer `sealed` classes, primary constructors, `record` types, target-typed `new()`, and collection expressions (`[]`).
- Use `var` for locals.
- Private fields are `_camelCase`. Constants and non-private `static readonly` fields are PascalCase. Do not qualify members with `this.`.
- Use expression bodies for one-line members.
- A single-statement `if` may omit braces.
- Use `static` lambdas when nothing is captured.
- Validate arguments at the top of public methods with `ArgumentNullException.ThrowIfNull` and `ArgumentException.ThrowIfNullOrEmpty`, followed by a blank line.
- Separate logical steps inside a method with blank lines.

### C# 15 features

Use the C# 14 and C# 15 features described in `docs/research/csharp-15.md`, following its Recommendations section. In particular:

- Do not use the `union` keyword with struct cases on per-frame paths: it boxes every value (about 24 B per Input Event, measured). Use a `[Union]` struct with `HasValue` and `TryGetValue`, which allocates nothing and keeps exhaustiveness checks.
- Do not use the memory safety preview or Runtime Async yet.

### Documentation comments

- Every type and member has XML documentation, including private fields.
- Properties start with "Gets" or "Gets or sets". Boolean returns say when they are `<see langword="true"/>`.
- Public types get a `<remarks>` section when the behavior is not obvious, and an `<example>` with `<code language="csharp">`.
- Use glossary terms from `CONTEXT.md`, capitalized as they appear there (Element, Behavior, Token).

### Tests

- xUnit v3 on Microsoft.Testing.Platform. Test projects live in `tests/<Project>.Tests/`, set `OutputType` to `Exe`, `IsAotCompatible` to `false` and `GenerateDocumentationFile` to `false`.
- Test classes have no namespace and are named `<Subject>Tests`.
- Test methods are sentences with underscores that state the behavior, for example `Adding_a_child_sets_its_parent_and_removing_clears_it`.
- Arrange, act and assert are separated by blank lines.

## Agent skills

### Issue tracker

Issues live as local markdown files under `.scratch/<feature>/`. See `docs/agents/issue-tracker.md`.

### Triage labels

Default five roles (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`), recorded as a `Status:` line in each issue file. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `CONTEXT.md` plus `docs/adr/` at the repo root. See `docs/agents/domain.md`.
