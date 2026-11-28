---
status: accepted
---

# Windows first, then macOS and Linux, each on its own GPU backend

Gooey supports Windows first, then macOS and Linux before the first public release; mobile and web are out of scope for version 1. All platform code sits behind one platform interface from the start, so adding the second platform is new code, not a rewrite. Rendering goes through Gooey's own thin GPU abstraction with one native backend per platform: Direct3D 12 first, then Metal and Vulkan. Gooey's renderer needs only a small part of a GPU API (instanced quads, a few shaders, textures and a swap chain), so three small backends carry less risk than a large cross-platform dependency, and Direct3D 12 gives the best frame pacing on Windows for ADR-0007.

## Considered Options

- **WebGPU through wgpu-native or Dawn**: one backend for every platform, but a large native dependency behind a C ABI, with its own release cycle.
- **Vulkan everywhere, with MoltenVK on macOS**: one API, but a translation layer on macOS and weaker frame-pacing control on Windows.

## Consequences

- The minimum Windows version is Windows 10 22H2. Windows 11 features, such as Snap Layouts (ADR-0015) and Mica, are used when present and degrade gracefully otherwise. Revisit the minimum at the public release.
- The backend choice is confirmed or refuted by the ADR-0002 spike.
- CI needs a headless rendering path (ADR-0021, `Gooey.Testing`) because CI runners usually have no GPU. Decided on 2026-11-28 (`docs/specs/core-framework/spec.md`): CI runs the Direct3D 12 backend on the WARP software adapter, so the real backend draws the golden images and runs the Scenarios, and a recording backend behind the same GPU interface captures draw lists for fast, exact tests. WARP timings are not GPU timings, so timing budgets compare only against a WARP baseline until a GPU runner exists.
