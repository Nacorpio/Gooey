# 01: Empty solution builds, tests and publishes in CI

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** the skeleton every later ticket builds on. A contributor clones the repo, builds one solution, runs its tests, and publishes a NativeAOT app, and CI does the same on every change. Nothing in it is a feature yet; it exists so the first feature ticket does not also have to invent the build, the test runner and CI.

- [ ] One solution in the `.slnx` format holds the packages of ADR-0021 that the core needs first (`Gooey`, `Gooey.Platform.Windows`, `Gooey.Rendering.D3D12`, `Gooey.Generators`, `Gooey.Testing`), laid out as the spec describes, with package IDs built from the single name property in `Directory.Build.props`.
- [ ] A TUnit test project runs one passing test.
- [ ] A NativeAOT smoke app publishes without trim or AOT warnings and runs to a clean exit.
- [ ] A GitHub Actions workflow on a Windows runner builds, runs the tests, publishes and runs the smoke app on every push and pull request.
- [ ] The build enforces the code style of `AGENTS.md` through `.editorconfig`, and fails on a violation.
