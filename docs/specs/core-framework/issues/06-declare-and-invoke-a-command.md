# 06: Declare a Command and invoke it by name

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an app declares a Command as a record, registers a handler, and invokes it by its name; a source generator produces the registry entry and the handler binding without reflection (ADR-0010). Key Bindings, menus, the palette, tests and Agents all use this registry later.

- [x] A record marked as a Command, with a stable name, becomes an entry in the Command registry through the source generator.
- [x] A handler is bound to the Command without reflection, and invoking the Command by name with its arguments runs the handler.
- [x] A Command without a Command Risk is a compile error, with a diagnostic that names the record.
- [x] Two Commands with the same name are a compile error.
- [x] Generator tests check the generated output and each diagnostic; the smoke app invokes one Command under NativeAOT.

## Comments

- Runtime types live in `src/Gooey/Commands` (namespace `Gooey.Commands`): `CommandAttribute`, `CommandRisk` (`Safe`, `Reversible`, `Destructive`; no zero member, so no implicit default), `CommandDescriptor` (name and risk), `CommandArguments` (named values; `Get<T>` and `GetOptional<T>`), `ICommand<TSelf>` (static abstract `Descriptor` and `Create`) and `CommandRegistry` (`Register<T>(Action<T>)`, `Invoke(name, arguments)`, `TryGetDescriptor`, `Descriptors`).
- `Gooey.Generators/CommandGenerator.cs` makes each `[Command]` partial record implement `ICommand<TSelf>`; the registry binds handlers through those static members, so no reflection. Diagnostics: GOOEY0001 no Command Risk (names the record), GOOEY0002 duplicate name, GOOEY0003 not a top-level, non-generic partial record. New diagnostics must be listed in `AnalyzerReleases.Unshipped.md` (RS2008 is an error).
- `Gooey.Generators` now references `Microsoft.CodeAnalysis.CSharp` 5.0.0 (private). Consumers in the repo reference it with `OutputItemType="Analyzer"` (`ReferenceOutputAssembly="false"` in the smoke app, `"true"` in `Gooey.Tests` for the generator tests). Packaging the generator inside the `Gooey` NuGet package is not done yet.
- Generator tests use `tests/Gooey.Tests/GeneratorHarness.cs`, which compiles a source string against the runtime and `Gooey.dll` and runs a generator. A later generator (Signals, the parameter JSON schema) can reuse it by taking the generator as a parameter.
- Not done here, left for later tickets: the parameter JSON schema and the XML summary as tool description (ADR-0010), Command results, and queuing Agent invocations at a frame boundary (ADR-0008).
