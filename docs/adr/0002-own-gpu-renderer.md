---
status: reconsider
---

# Own GPU renderer instead of Skia

Gooey draws with its own GPU renderer (D3D12 or Vulkan through Silk.NET or TerraFX): instanced quads, SDF shaders for shapes and shadows, a glyph atlas for text, and damage tracking so an unchanged frame costs almost nothing. Avalonia and most other .NET frameworks use Skia, which puts every one of them under the same performance limit. A renderer designed for UI batches is the main way Gooey can be measurably faster. The cost is large: this is the biggest piece of work in the project, and Skia's broad feature set (paths, filters, PDF output) has to be added back only when needed.

## Considered Options

- **SkiaSharp**: fast to start with and complete, but gives no performance advantage over competitors.
- **Vello through a C ABI**: modern GPU vector renderer, but it adds a Rust build dependency and a native boundary.

## Measurement: reconsider

Marked for reconsideration on 2026-11-28 after the Chat List spike (`.scratch/architecture-spikes/issues/01-chat-list-spike.md`), following its decision rule. Gooey's renderer allocated 0 bytes per frame and did 2 to 5 times less work per frame at p99 than SkiaSharp on Direct3D 12, with the gap growing with density and scroll speed. But its end-to-end p99 frame time was not clearly better: with uncapped frames, presentation dominated both variants' p99 on the test machine. The decision is not reversed; it waits for a measurement with paced frames and equal text quality (`.scratch/architecture-spikes/issues/04-paced-frame-renderer-measurement.md`). Until then, the renderer interface should stay narrow enough that a Skia-backed implementation could be used behind it.
