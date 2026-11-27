---
status: proposed
---

# Own GPU renderer instead of Skia

Gooey draws with its own GPU renderer (D3D12 or Vulkan through Silk.NET or TerraFX): instanced quads, SDF shaders for shapes and shadows, a glyph atlas for text, and damage tracking so an unchanged frame costs almost nothing. Avalonia and most other .NET frameworks use Skia, which puts every one of them under the same performance limit. A renderer designed for UI batches is the main way Gooey can be measurably faster. The cost is large: this is the biggest piece of work in the project, and Skia's broad feature set (paths, filters, PDF output) has to be added back only when needed.

## Considered Options

- **SkiaSharp**: fast to start with and complete, but gives no performance advantage over competitors.
- **Vello through a C ABI**: modern GPU vector renderer, but it adds a Rust build dependency and a native boundary.
