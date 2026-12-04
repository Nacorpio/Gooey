---
status: accepted
---

# Own GPU renderer instead of Skia

Gooey draws with its own GPU renderer (D3D12 or Vulkan through Silk.NET or TerraFX): instanced quads, SDF shaders for shapes and shadows, a Glyph Atlas for text, and damage tracking so an unchanged frame costs almost nothing. Avalonia and most other .NET frameworks use Skia, which puts every one of them under the same performance limit. A renderer designed for UI batches is the main way Gooey can be measurably faster. The cost is large: this is the biggest piece of work in the project, and Skia's broad feature set (paths, filters, PDF output) has to be added back only when needed.

## Considered Options

- **SkiaSharp**: fast to start with and complete, but gives no performance advantage over competitors.
- **Vello through a C ABI**: modern GPU vector renderer, but it adds a Rust build dependency and a native boundary.

## Measurement

Accepted on 2026-11-28 after two spikes. The Chat List spike (`docs/specs/architecture-spikes/issues/01-chat-list-spike.md`) showed that Gooey's renderer allocated 0 bytes per frame and did 2 to 5 times less work per frame at p99 than SkiaSharp on Direct3D 12, but with uncapped frames, presentation dominated both variants' p99 frame time, so the decision was first marked for reconsideration. The paced-frame follow-up (`docs/specs/architecture-spikes/issues/04-paced-frame-renderer-measurement.md`) measured both at 144 Hz with a waitable swap chain and equal text quality: on the dense Chat List, Gooey's renderer missed half as many frames (1.3 % against 2.6 %, pooled over about 25,000 frames each), skipped 2.5 times fewer display refreshes, and used about 10 times less GPU time. On a sparse screen both missed about 1 % of frames, mostly for reasons outside either renderer.

Accepting comes with two conditions: text quality stays at least at Skia's level as the renderer grows (gamma-correct blending and color emoji are still to do), and the renderer stays behind the narrow GPU interface of ADR-0016, so it can be measured against a Skia-backed path again.

Note (2026-11-30): gamma-correct blending and subpixel positioning landed with core-framework ticket 13, which records the comparison with Skia. Color emoji are still to do.

## Bindings

Decided on 2026-11-28 (`docs/specs/core-framework/spec.md`): Win32 and Direct3D 12 are reached through `TerraFX.Interop.Windows`, not Silk.NET. The Chat List spike used it and allocated 0 bytes per frame; it is blittable and NativeAOT-clean, and one package covers both the window and the GPU.
