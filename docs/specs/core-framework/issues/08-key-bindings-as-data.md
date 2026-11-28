# 08: Key Bindings as data

Status: ready-for-agent
Type: task
Blocked by: 06

**What to build:** Key Bindings are data that map a key chord to a Command name, so an app ships defaults and users can change them. Delivering key presses to these bindings is part of M4; this ticket covers the data and its resolution.

- [x] A Key Binding maps a key chord, including multi-key chords, to a Command name and optional arguments.
- [x] A set of Key Bindings loads from data and resolves a chord to its Command.
- [x] A binding to a Command name that is not registered is reported.
- [x] Two bindings for the same chord in the same scope are reported as a conflict.
- [x] Tests cover loading, resolution, unknown Commands and conflicts.

## Comments

- Types live in `src/Gooey/Commands` (namespace `Gooey.Commands`), each in its own file: `KeyModifiers` (flags: `Ctrl`, `Alt`, `Shift`, `Meta`), `KeyStroke` (modifiers plus a key name, compared case-insensitively), `KeyChord` (one or more strokes, `Parse`/`TryParse` of `"Ctrl+K Ctrl+S"`, `IsPrefixOf`), `KeyBinding` (chord, Command name, `CommandArguments`, optional scope), `KeyBindingSet`, `KeyBindingProblem` and `KeyBindingProblemKind` (`InvalidEntry`, `UnknownCommand`, `Conflict`). The Command generator was not touched.
- Data format: a JSON array of `{ "key", "command", "args"?, "scope"? }`, read with `JsonDocument` (no reflection, AOT-clean). `args` values load as `string`, `bool`, `int` (or `long`), `double` or `null`; once the parameter schema (07) exists, M4 or a later ticket can convert them to the declared parameter types.
- `KeyBindingSet.Load(json, registry)` never throws on bad data: every problem goes to `Problems` with a message naming the chord and the Command. Unknown-Command bindings and conflicting bindings are left out of resolution; the earlier binding keeps a chord. A chord that starts another chord in the same scope is a conflict too.
- Resolution: `TryResolve(chord, scope, out binding)` looks in the scope, then the global bindings. `IsPrefix(chord, scope)` tells the M4 key dispatcher to wait for the next stroke. Key names are free-form strings until M4 defines a key enum; there is no layering of user overrides over defaults yet (a later ticket can merge sets so a user binding replaces a default instead of conflicting).
