# 01 Architecture overview

Gooey owns its whole stack: the window, input, layout, text and the GPU renderer. Nothing between your app and the GPU belongs to another UI framework. That is what lets Gooey promise numbers (ADR-0012) instead of hoping for them.

## Layers

```mermaid
flowchart TB
    App["Your app<br/>function Components, Signals, Commands"]
    subgraph Core["Gooey (core package)"]
        Elements["Element store<br/>structs in arrays, by ID"]
        Signals["Signals and Environment"]
        Layout["Layout<br/>flex, grid, virtualization"]
        Styling["Styling<br/>Tokens, Themes, Style tables"]
        Input["Input routing<br/>Interceptors, Behaviors, Commands"]
        Automation["Automation Tree"]
        Text["Text<br/>HarfBuzz shaping, run cache"]
        Render["Render recording<br/>quads, glyphs, layers"]
    end
    Platform["Gooey.Platform.Windows<br/>window, Window Chrome, IME, input,<br/>fonts, picture decoding"]
    Gpu["Gooey.Rendering.D3D12<br/>swap chain, pipelines, atlas"]
    Generators["Gooey.Generators<br/>source generators, compile time"]

    App --> Core
    Generators -. generates bindings, schemas, registries .-> App
    Core --> Platform
    Core --> Gpu
```

The core package has no platform or GPU code (ADR-0021). The platform and GPU packages sit behind small interfaces, so macOS (Metal) and Linux (Vulkan) are new code behind the same interfaces, not a rewrite (ADR-0016).

| Package | Holds |
| --- | --- |
| `Gooey` | Elements, Signals, layout, styling, Commands, the Automation Tree |
| `Gooey.Platform.Windows` | Win32 windows, Window Chrome hit testing, input and IME, fonts and picture decoding |
| `Gooey.Rendering.D3D12` | The Direct3D 12 backend |
| `Gooey.Generators` | Source generators for bindings, Commands, schemas and registries |
| `Gooey.Testing` | Headless windows for tests and Scenarios |
| `Gooey.Automation.Mcp` | The opt-in MCP server for external Agents |

## One frame, start to finish

```mermaid
sequenceDiagram
    participant OS as Operating system
    participant Loop as Frame loop (UI thread)
    participant Store as Element store
    participant GPU as GPU backend

    OS->>Loop: Input Events, resize, timer
    Loop->>Loop: drain queued Signal writes and Agent calls
    Loop->>Store: route Input Events (Interceptors, Behaviors)
    Loop->>Store: advance Animations (one pass over arrays)
    Loop->>Store: layout dirty subtrees only
    Loop->>GPU: record visible quads and glyphs into mapped buffers
    GPU->>OS: present (waitable swap chain)
    Note over Loop: 0 bytes allocated in this whole sequence
```

Input routing, Interceptors and Animations arrive in later milestones. Layout is a measure-and-arrange protocol with a stack layout, flexbox, positioning, scrolling and a virtualized list built on it (see [02 Elements and Components](02-elements-and-components.md)); grid layout is not built yet. Layout is measured in isolation on dense trees, and CI judges it against recorded baselines (see [07 The frame loop](07-frame-loop.md)). In the On Demand Render Mode this sequence runs only when something changed. An idle app draws nothing (ADR-0007).

## Why it is built this way

- **No reflection, no runtime code generation.** Gooey is published with NativeAOT (ADR-0001), so everything that other frameworks discover at runtime (bindings, Commands, Style lookups) is generated at compile time by `Gooey.Generators`.
- **Data over objects.** Element data lives in arrays of structs addressed by integer ID (ADR-0003), which keeps hot loops in the CPU cache and keeps the garbage collector idle.
- **Measured, not assumed.** Performance claims get a Scenario with a Performance Budget that CI checks (ADR-0012). Today CI judges the cold start (see [03 Rendering](03-rendering.md)) and the token stream (see [07 The frame loop](07-frame-loop.md)).
