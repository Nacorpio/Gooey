---
status: accepted
---

# Packages are split by layer and platform, under a working name

Gooey ships as separate packages, split by layer and platform: `Gooey` (the core: Elements, Signals, layout, styling and Commands), `Gooey.Platform.Windows`, `Gooey.Rendering.D3D12`, `Gooey.Generators` (source generators), `Gooey.Automation.Mcp` (the opt-in MCP server of ADR-0010), `Gooey.Testing` (headless windows for tests and the Scenarios of ADR-0012), and later `Gooey.UnitsNet`. The core has no platform or GPU code, which keeps the platform interface of ADR-0016 honest, and an app on one operating system ships only that platform's code. The split stays coarse: no package exists for only one or two types. One assembly with everything was rejected because it would force every app to carry every platform's code.

Note (2026-11-28): the `components` spec adds `Gooey.Components`, the built-in Components and their public Behaviors. It depends on `Gooey` without `InternalsVisibleTo`, so the compiler enforces that built-in Components use only public APIs (ADR-0004).

Note (2026-11-28): the `media` spec adds `Gooey.Media` (the platform-neutral video and audio API and Components) and `Gooey.Media.Windows` (Media Foundation and WASAPI), so an app that plays no media ships no codec glue.

Note (2026-11-28): the `ui-documents` spec adds `Gooey.Documents`, which parses, validates, renders, patches and reads back UI Documents. It depends on `Gooey.Components`, so an app without generated UI ships no parser. Its schema generator lives in `Gooey.Generators`.

Note (2026-11-28): the `code-and-text-views` spec adds `Gooey.Code` (Text View, Code Editor, Diff, Log, Hex and JSON viewers) and, later, `Gooey.Code.Lsp` (the Language Server Protocol client).

Note (2026-11-28): the `viewers-and-canvas` spec adds `Gooey.Canvas` (Infinite Canvas, Diagram Surface, Node Graph Editor) and the opt-in `Gooey.Pdf` (PDF Viewer with PDFium; ADR-0026 to follow).

Note (2026-11-28): the `review-and-inspection` spec adds `Gooey.Inspection`, the tool Components shared by `Gooey.Reviewer` and the Inspector.

Note (2026-11-28): the `rich-text-editing` spec adds `Gooey.RichText` (the Schema and Step engine, the Rich Text Box, the Document Editor and the Formatting Toolbar), which depends on `Gooey.Markdown`.

Note (2026-11-28): the `media-and-audio` spec adds `Gooey.Chat.Media`, a bridge that depends on `Gooey.Chat` and `Gooey.Media` (the Chat List voice message template and queue), so neither depends on the other, and later `Gooey.Media.Opus`, which wraps libopus.

Note (2026-11-28): the `collaboration` spec adds `Gooey.Collaboration` (comments, Comment Anchors, awareness and Live Cursors), which depends on `Gooey.RichText`, and `Gooey.Collaboration.Yjs` (a CRDT adapter wrapping yffi through P/Invoke), so apps that only want comments ship no native CRDT library.

Note (2026-11-28): the `planning-and-scheduling` spec adds `Gooey.Scheduling` (the Scheduler, recurrence, iCalendar and the Gantt Chart), which depends on `Gooey.Components` and the data-views Tree Grid. The shared Time Axis stays in `Gooey.Components`.

Note (2026-11-28): the `creative-and-pro-tool-controls` spec adds `Gooey.Creative` (the Curve and Easing Editors, the Layers Panel, Rulers and Guides, the Snap Service, the Keyframe Timeline and the Transport Bar). The Scrub Field and the Tool Palette stay in `Gooey.Components`, and `IPointerLock` and `Curve` in the core.

Note (2026-11-28): the `element-reviewer` spec adds `Gooey.Reviewer` (the state matrix, the Review Record, the wizard and its Strategies) and `Gooey.Tool`, the `dotnet gooey` tool whose `review` command starts it and which later tools can extend. Neither is referenced by apps at runtime.

Note (2026-11-28): the `vector` spec adds `Gooey.Vector` (the SVG and Lottie parsers and the Vector Image Component). The `Path` type and path rendering stay in `Gooey` and the renderer, because CSS clip paths and custom drawing need them without SVG.

Note (2026-11-28): the `chat-list` spec adds `Gooey.Chat` (the Chat List, the Chat Composer and their Strategies). It depends on `Gooey.Components` and `Gooey.Markdown`; media reaches it through an attachment Slot, so it does not depend on `Gooey.Media`.

Note (2026-11-30): the `extensions` spec puts `IExtension`, `ExtensionContext` and the app builder in `Gooey`, and the `Register` generator and Extension analyzers in `Gooey.Generators`. Every package above that adds Components, Commands or other contributions is an Extension added through `AddExtension`, like a third-party package.

Note (2026-12-07): the `ai-providers` spec adds `Gooey.Ai`: the provider interfaces, shared types, Credential Sources and the provider registry, with no network code for any specific service. It depends on nothing else in Gooey. Each service is its own package that widens it (`Gooey.Ai.OpenRouter`, `Gooey.Ai.SystemOne`).

Note (2026-12-07): `Gooey.Ai.OpenRouter` exists. It depends on `Gooey.Ai` only, uses `HttpClient` and source-generated `System.Text.Json`, and is NativeAOT-clean (`samples/Gooey.Ai.Smoke`).

## Working name

"Gooey" is a working name. It is free on NuGet (checked on 2026-11-28: no package `Gooey` and none starting with `Gooey.`), but it may change before the first public package. To keep a rename cheap, the name lives in one place: a single root namespace, and one `Directory.Build.props` property from which package IDs are built. The `Gooey.` ID prefix should be reserved on NuGet before the first public package: `docs/specs/architecture-spikes/issues/03-reserve-nuget-prefix.md`.
