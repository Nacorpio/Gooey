# 09 Extending Gooey

Every module in Gooey has a seam where its behavior can be replaced or extended. The rule behind this: built-in Components and modules use only public APIs, so anything Gooey does, an app or an Extension can do differently (ADR-0004).

## Where you can override what

```mermaid
mindmap
  root((Gooey))
    Appearance
      Tokens and Themes
      Styles per Part
      Style Variants
      Custom Visual
    Content
      Slots
      Overlays for popups
    Interaction
      Behaviors, added or replaced
      Interceptors
      Key Bindings
      Commands
    Layout
      Measure and arrange protocol
      Virtualizing layouts
    Platform
      Platform interface per OS
      GPU backend interface
      Picture decoder
      Damage merging strategy
    Development
      Hot Reload strategy
    Text
      Font fallback chains
      Shaping cache policy
    Data
      Custom animatable types
      Custom schema types for UI Documents
```

## The patterns behind the seams

Gooey uses a few well-known design patterns where they make code faster or clearer. Each one is chosen because it keeps the per-frame path free of allocations and virtual calls.

| Pattern | Where | Why it fits |
| --- | --- | --- |
| Strategy | Behaviors, layouts, GPU backends, platform layer, picture decoding (`IPictureDecoder`), damage merging (`IDamageStrategy`), font fallback (`IFontFallbackStrategy`), the Components a Hot Reload update affects (`IHotReloadStrategy`) | Swap one algorithm without touching the rest; chosen once per Element or app, not per frame |
| Chain of responsibility | Interceptors, then Behaviors | Each link can handle an Input Event or pass it on, in a fixed and inspectable order |
| Command | Commands and the Command registry | One intent, many triggers: keys, buttons, palette, Agents |
| Observer | Signals | Only readers of a changed value update |
| Flyweight | Style tables, glyph atlas, shaped text cache | Many Elements share one resolved Style row or one glyph |
| Data-oriented structure of arrays | Element store, Animations | Hot loops walk contiguous memory with no pointer chasing |
| Builder | Style builders, Theme builders | Readable configuration that runs once and produces flat data |
| Registry with source generation | Components, Commands, Tokens | Discovery at compile time instead of reflection, which works under NativeAOT |
| Object pool and ring buffer | GPU upload buffers, Frame Timeline, text run cache | Reuse instead of allocate |

Patterns that would put a virtual call or an allocation on every Element in every frame, such as deep inheritance hierarchies or a visitor over objects, are avoided in hot paths.

## Example: replacing the Fallback Chain

The fonts that draw the characters a Text's font lacks are chosen by a Strategy, `window.FontFallback` (see `03-rendering.md`). A list is usually enough:

```csharp
window.FontFallback = new FontFallbackChain(["Yu Gothic", .. FontFallbackChain.Default.Families]);
```

The same Strategy chooses the font of emoji: the first color font it names that has the emoji wins (see "Color emoji" in `03-rendering.md`).

## Example: another picture decoder

Encoded pictures reach Gooey through `IPictureDecoder`. An app that needs a format Windows has no codec for, or wants to decode with a library of its own, provides one: to every window through its platform, or to a window or a subtree through the Environment.

```csharp
public sealed class QoiDecoder(IPictureDecoder fallback) : IPictureDecoder
{
    public Picture Decode(ReadOnlySpan<byte> encoded) =>
        encoded.StartsWith("qoif"u8) ? DecodeQoi(encoded) : fallback.Decode(encoded);
}

var environment = EnvironmentValues.Empty.With<IPictureDecoder>(new QoiDecoder(platform.PictureDecoder));
using var window = new Window(platform, gpu, new WindowOptions("Gallery", new PixelSize(800, 600)) { Environment = environment });
```

## Example: replacing a Behavior

```csharp
// Planned API: a Button that asks for confirmation before it invokes.
public sealed class ConfirmBeforeInvoke(string question) : IBehavior<PressInput>
{
    public void Handle(in PressInput input, ref BehaviorContext context)
    {
        if (!context.Overlay.Confirm(question))
            context.Handle();
    }
}

Button.Create(new()
{
    Label = "Delete chat",
    Variant = "danger",
    Behaviors = [Behaviors.Press, new ConfirmBeforeInvoke("Delete this chat?")],
});
```

## Example: a custom layout

```csharp
// Planned API: the same measure-and-arrange protocol that built-in layouts use.
public sealed class MasonryLayout(int columns) : ILayout
{
    public Size Measure(LayoutChildren children, Constraints constraints) { /* ... */ }
    public void Arrange(LayoutChildren children, Rect bounds) { /* ... */ }
}
```

## Extensions

An **Extension** is a NuGet package that adds Components, Behaviors, Commands, Styles or Themes. Under NativeAOT, code Extensions are compiled into the app and registered by source generators. Themes and UI Documents are data and can be added after the app ships (ADR-0006).
