# 01: Empty solution builds, tests and publishes in CI

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** the skeleton every later ticket builds on. A contributor clones the repo, builds one solution, runs its tests, and publishes a NativeAOT app, and CI does the same on every change. Nothing in it is a feature yet; it exists so the first feature ticket does not also have to invent the build, the test runner and CI.

- [x] One solution in the `.slnx` format holds the packages of ADR-0021 that the core needs first (`Gooey`, `Gooey.Platform.Windows`, `Gooey.Rendering.D3D12`, `Gooey.Generators`, `Gooey.Testing`), laid out as the spec describes, with package IDs built from the single name property in `Directory.Build.props`.
- [x] A TUnit test project runs one passing test.
- [x] A NativeAOT smoke app publishes without trim or AOT warnings and runs to a clean exit.
- [x] A GitHub Actions workflow on a Windows runner builds, runs the tests, publishes and runs the smoke app on every push and pull request.
- [x] The build enforces the code style of `AGENTS.md` through `.editorconfig`, and fails on a violation.

## Comments

- Layout: `Gooey.slnx` at the root; packages in `src/<Package>/<Package>.csproj`, tests in `tests/Gooey.Tests` (TUnit), the NativeAOT smoke app in `samples/Gooey.Smoke`. `benchmarks/` does not exist yet.
- Naming: `Directory.Build.props` holds `<ProductName>Gooey</ProductName>`. Each project sets `AssemblyName` and `RootNamespace` to `$(ProductName)` or `$(ProductName).<Suffix>`; the package ID defaults to the assembly name. New projects follow the same pattern.
- Package versions are central, in `Directory.Packages.props`. `TreatWarningsAsErrors` is on for every project, so a missing XML doc (CS1591), a trim or AOT warning, or a style warning breaks the build.
- `Gooey.Generators` targets `netstandard2.0` with `IsAotCompatible` off; it has no Roslyn package reference yet.
- `global.json` pins `11.0.100-rc.1` with `rollForward: latestFeature`, and selects Microsoft.Testing.Platform for `dotnet test`. CI installs the released 11.0.1xx SDK. When building with an rc SDK, `Directory.Build.props` suppresses the NuGet advisory GHSA-p3jp-9v83-76w9 on the rc ILCompiler package.
- In tests, `Assembly` is ambiguous with TUnit's `HookType.Assembly`; write `System.Reflection.Assembly`.
- Commands (the same as `.github/workflows/ci.yml`):
  - `dotnet build Gooey.slnx -c Release`
  - `dotnet test --solution Gooey.slnx -c Release`
  - `./eng/Test-StyleEnforcement.ps1` builds `tests/StyleViolations` (not in the solution) and checks that it fails with IDE0161, IDE0040 and IDE1006.
  - `dotnet publish samples/Gooey.Smoke/Gooey.Smoke.csproj -c Release -r win-x64 -o artifacts/smoke`, then run `artifacts/smoke/Gooey.Smoke.exe` and expect exit code 0.
