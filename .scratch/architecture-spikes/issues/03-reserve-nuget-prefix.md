# Reserve the Gooey. package ID prefix on NuGet

Status: ready-for-human
Type: task

ADR-0021 splits Gooey into packages named `Gooey`, `Gooey.Platform.Windows`, `Gooey.Rendering.D3D12` and so on. On 2026-11-28 no package `Gooey` and none starting with `Gooey.` existed on NuGet, but anyone can publish one until the prefix is reserved. A reserved prefix also shows a verified badge on every Gooey package.

This needs the owner's NuGet account, so an agent cannot do it.

## Steps

1. Decide whether "Gooey" is the final name (ADR-0021 calls it a working name). Reserve only the final name.
2. Sign in to nuget.org with the account that will publish the packages.
3. Request a reservation for the `Gooey` ID prefix, following NuGet's ID prefix reservation process.

## Done when

- The reservation is approved, or the name was changed and this issue is closed as `wontfix` with the reason.
