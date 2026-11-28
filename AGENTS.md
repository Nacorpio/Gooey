## Code style

Follow the style of the Silo project (`C:\Users\Black\source\repos\Silo`), with two deliberate differences, both enforced as build errors by `.editorconfig`:

- **Every member has an explicit access modifier, including `private`** (IDE0040). Silo omits `private`.
- **Private fields, instance and static, are `_camelCase`**, for example `private int _count;` and `private static readonly Lock _gate = new();` (IDE1006). Silo uses camelCase without a prefix.

Take only the code style and the XML documentation style from Silo. Do not copy anything else from it (architecture, project layout, build or test setup, Markdown docs, code or names) unless the user asks for that specific thing.

`Directory.Build.props` holds net11.0, latest C#, nullable on, implicit usings, AOT-compatible, and XML documentation generated.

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

Follow the XML documentation style of Silo.

- Every type and member has XML documentation, including private fields and enum members.
- Keep a summary to one line when it fits: `/// <summary>The number of increments.</summary>`. Use a multi-line summary only when one line cannot hold it.
- Write plain, short sentences that say what a thing is or does for its caller, not how it is implemented.
- Properties start with "Gets" or "Gets or sets", and end with the default when there is one: "The default is `<see langword="null"/>`."
- Constructors start with "Creates", followed by the state of the new object: "Creates a Chat List with no messages."
- `<param>` describes the value, with its unit or format where it matters: "The Class name, without the leading dot."
- `<returns>` for a Boolean says when it is `<see langword="true"/>`, and adds when it is `<see langword="false"/>` only if that is not obvious.
- `<exception>` states the condition that causes it: "`<paramref name="name"/>` is empty, or the owner already declares a property with that name."
- Interface implementations and overrides use `/// <inheritdoc/>` unless they behave differently from the base.
- Public types get `<remarks>`, with one `<para>` per idea, when the behavior is not obvious, and an `<example>` with `<code language="csharp">` that shows typical use. Escape `<` and `>` in code examples as `&lt;` and `&gt;`.
- Refer to code with `<see cref="..."/>`, to keywords with `<see langword="..."/>`, to parameters with `<paramref name="..."/>`, and to literal values and names that are not symbols with `<c>...</c>`. Do not use `<value>` or `<seealso>`.
- Use glossary terms from `CONTEXT.md`, capitalized as they appear there (Element, Behavior, Token).
- Line comments (`//`) are rare. Use one only to explain *why* code does something that would otherwise look wrong, as a full sentence. Never restate what the code does.

### Tests

- Test classes have no namespace and are named `<Subject>Tests`.
- Test methods are sentences with underscores that state the behavior, for example `Pressing_enter_without_shift_invokes_the_send_command`.
- Arrange, act and assert are separated by blank lines.

## Design principles

- **Performance exists to show more information at once.** Headroom in the frame budget is spent on density: more Elements on screen, more live data, larger lists and trees, without dropping frames. Scenarios and budgets should therefore test dense screens, not only typical ones.
- **Beat the competitors on every measurable aspect.** Frame time, allocations, startup, memory and input latency are compared with Avalonia, WPF, MAUI and Electron (ADR-0012). A design that is slower than theirs on any of these needs a written reason.
- **Quality is not traded for speed.** Built-in Components must look clean and polished, feel responsive and be richly interactive: crisp text, smooth Animations, immediate feedback on input, complete states (hover, pressed, focus, disabled), and the interactions users expect (keyboard navigation, drag, selection, context menus, touch and pen where they apply). Performance work that degrades how a Component looks or feels is not a win.
- **Every module can be overridden.** Give each module a public seam (a Strategy interface, a registry, a Behavior, an Interceptor, a Token) so apps and Extensions can replace its behavior. Built-in code uses only public APIs (ADR-0004).
- **Use design patterns where they improve performance or readability**, not for their own sake. `docs/humans/09-extending-gooey.md` lists the patterns Gooey uses and where. Keep virtual calls and allocations out of per-frame loops.

## Documentation for humans

`docs/humans/` explains Gooey's concepts to people, with Mermaid diagrams in Markdown and code examples of the API. Do not use HTML documents there unless a concept cannot be shown any other way. When a change alters a system that a guide describes (for example the input or rendering flow), update the guide in the same change.

## Agent skills

### Issue tracker

Issues and specs live as markdown files under `docs/specs/<feature>/`. See `docs/agents/issue-tracker.md`.

### Triage labels

Default five roles (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`), recorded as a `Status:` line in each issue file. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `CONTEXT.md` plus `docs/adr/` at the repo root. See `docs/agents/domain.md`.
