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
      Line breaker
      Shaping cache policy
    Data
      Custom animatable types
      Custom schema types for UI Documents
```

## The patterns behind the seams

Gooey uses a few well-known design patterns where they make code faster or clearer. Each one is chosen because it keeps the per-frame path free of allocations and virtual calls.

| Pattern | Where | Why it fits |
| --- | --- | --- |
| Strategy | Behaviors, layouts (`ILayout`, and `IVirtualizingLayout` for one that keeps what it learned about items), GPU backends, platform layer, picture decoding (`IPictureDecoder`), damage merging (`IDamageStrategy`), font fallback (`IFontFallbackStrategy`), line breaking (`ILineBreaker`), Glyph Atlas eviction (`IGlyphEvictionStrategy`), the Components a Hot Reload update affects (`IHotReloadStrategy`) | Swap one algorithm without touching the rest; chosen once per Element or app, not per frame |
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

## Example: another line breaker

Where the lines of a Text may end is decided by a Strategy, `window.LineBreaker`. The built-in `UnicodeLineBreaker` follows UAX 14. An app that knows the words of Thai, or that must not break code at a slash, replaces it, and can leave everything else to the built-in one:

```csharp
// Lets a line end after an underscore too, as for long identifiers.
public sealed class Identifiers : ILineBreaker
{
    public LineBreak FindNextBreak(ReadOnlySpan<char> text, int start)
    {
        var found = UnicodeLineBreaker.Default.FindNextBreak(text, start);
        var underscore = text[start..found.Index].IndexOf('_');

        return underscore < 0 || start + underscore + 1 == found.Index ? found : new(start + underscore + 1, false);
    }

    // How much of an unchanged beginning keeps its places, so a streaming Text is not looked through again.
    public int GetStableLength(ReadOnlySpan<char> text, int unchangedLength) => UnicodeLineBreaker.Default.GetStableLength(text, unchangedLength);
}

window.LineBreaker = new Identifiers();
```

Gooey still keeps grapheme clusters whole and still breaks a word that is wider than the Text, whatever the breaker says.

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

A layout implements `ILayout`, the protocol `StackLayout` is written on (ADR-0028). This masonry layout puts each child in the shortest column, and lets a child span several. The tests of Gooey compile and run it (`tests/Gooey.Tests/MasonryLayout.cs`).

```csharp
public sealed record MasonryLayout(int Columns, float Gap) : ILayout
{
    public const int MostColumns = 16;

    public static readonly LayoutProperty<int> Span = new(1);

    public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints)
    {
        var width = constraints.MaxWidth;
        var height = Place(children, width, arranges: false);

        return new LayoutSize(width, height);
    }

    public void Arrange(LayoutChildren children, LayoutSize size) => Place(children, size.Width, arranges: true);

    private float Place(LayoutChildren children, float width, bool arranges)
    {
        var column = (width - (Gap * (Columns - 1))) / Columns;
        Span<float> heights = stackalloc float[MostColumns];
        heights = heights[..Columns];
        heights.Clear();
        foreach (var child in children)
        {
            var span = Math.Clamp(child.Get(Span), 1, Columns);
            var first = 0;
            var top = float.PositiveInfinity;
            for (var i = 0; i + span <= Columns; i++)
            {
                var lowest = 0f;
                foreach (var height in heights.Slice(i, span))
                    lowest = Math.Max(lowest, height);

                if (lowest < top)
                    (first, top) = (i, lowest);
            }

            var wide = (column * span) + (Gap * (span - 1));
            var size = child.Measure(new LayoutConstraints(wide, wide, 0f, float.PositiveInfinity));
            if (arranges)
                child.Arrange(new LayoutRect(first * (column + Gap), top, wide, size.Height));

            heights.Slice(first, span).Fill(top + size.Height + Gap);
        }

        var tallest = 0f;
        foreach (var height in heights)
            tallest = Math.Max(tallest, height - Gap);

        return tallest;
    }
}
```

```csharp
var board = window.AddBox(new Rect(0f, 0f, 600f, 0f), Color.White); // As tall as its tallest column.
board.Layout = new MasonryLayout(Columns: 3, Gap: 12f);
board.AddBox(new Rect(0f, 0f, 0f, 120f), Color.Black);
Element banner = board.AddBox(new Rect(0f, 0f, 0f, 40f), Color.Black);
banner.SetLayoutValue(MasonryLayout.Span, 3);
```

A virtualizing layout reads only the children it needs. On a virtualized Element (`MountVirtual`), `children.Count` is the number of items and `children[i]` builds the child of item `i` the first time it is read, so a layout that reads the items inside `children.Viewport` builds only those. `VirtualListLayout` is written on exactly this, and uses nothing else. This sketch leaves out its bookkeeping (`FirstItemAt`, `TopOf`, `Loose` and the shift stand for it):

```csharp
public void Arrange(LayoutChildren children, LayoutSize size)
{
    var view = children.Viewport;                       // What can be seen, from the top of this Element.
    for (var i = FirstItemAt(view.Start); i < children.Count && TopOf(i) <= view.End; i++)
    {
        var child = children[i];                        // Builds the child, or reuses one that scrolled out.
        child.Arrange(new LayoutRect(0f, TopOf(i), size.Width, child.Measure(Loose(size.Width)).Height));
    }

    // If items above the view were measured and differ from the estimate, keep the view still:
    children.ScrollBy(whatTheTopItemMoved);
}
```

A layout that keeps something per item, such as measured heights, implements `IVirtualizingLayout.ItemsChanged` to move it with the items when one is inserted, removed or moved.

```mermaid
classDiagram
    direction LR
    class ILayout {
        Measure(children, constraints) LayoutSize
        Arrange(children, size)
        Padding LayoutInsets
        MeasureMinimum(children, axis, across) float
    }
    class LayoutChildren {
        Count
        this[index] LayoutChild
    }
    class LayoutChild {
        OwnSize
        Get(property)
        Measure(constraints) LayoutSize
        MeasureMinimum(axis, across) float
        Padding LayoutInsets
        Arrange(rectangle)
    }
    ILayout <|.. StackLayout
    ILayout <|.. FlexLayout
    ILayout <|.. MasonryLayout
    ILayout ..> LayoutChildren
    LayoutChildren o-- LayoutChild
```

Rules for a layout:

- Use a record for a layout without state. Assigning an equal one changes nothing.
- Declare each value a child can set as a static `LayoutProperty<T>`. Reading one allocates nothing.
- `Measure` returns a finite size, also when a constraint has no limit. A layout that fills the width it is offered, as this one does, needs a given width.
- `Arrange` must not rely on `Measure` having run: an Element whose size is already decided is not measured.
- Do not change the window from a layout, and do not allocate: use `stackalloc`, fields or a reused buffer.
- Call `Element.InvalidateLayout` when something outside the Element tree changes what the layout would do.
- Speak of start and end only. A right-to-left Flow Direction mirrors what your layout places, with nothing to write.

Two members have defaults, for layouts that live inside a `FlexLayout`:

- `MeasureMinimum` says how small the content can get along one axis, which a flex layout asks before it shrinks your Element. By default it is what `Measure` returns with no limit on that axis, or `0` if that is infinite, as for the masonry above. Implement it when your content can wrap, or may be shrunk further:

```csharp
public float MeasureMinimum(LayoutChildren children, LayoutAxis axis, float across)
{
    if (axis == LayoutAxis.Vertical)
        return Measure(children, new LayoutConstraints(across, across, 0f, float.PositiveInfinity)).Height;

    var widest = 0f;
    foreach (var child in children)
        widest = Math.Max(widest, child.MeasureMinimum(LayoutAxis.Horizontal, float.PositiveInfinity));

    return widest;
}
```

- `Padding` is the room your layout keeps inside the edges of its Element. A flex layout above never shrinks the Element below it.

`FlexLayout` itself is written on these public members alone, and keeps what a pass needs about each child in an array per thread that only grows, which is how a layout that cannot use `stackalloc` stays free of allocations.

## Extensions

An **Extension** is a NuGet package that adds Components, Behaviors, Commands, Styles or Themes. Under NativeAOT, code Extensions are compiled into the app and registered by source generators. Themes and UI Documents are data and can be added after the app ships (ADR-0006).

## AI providers

`Gooey.Ai` is the provider-neutral base for talking to models. An **AI Provider** (`IAiProvider`) has a stable ID, a display name and a list of models; what it can do beyond that is added by implementing capability interfaces on the same object. An app registers providers once and asks the `AiProviderRegistry` for the capability it needs, instead of casting:

```csharp
var registry = new AiProviderRegistry();
registry.Register(new MyProvider());

// Throws KeyNotFoundException (no such ID) or InvalidOperationException (no such capability).
var chat = registry.Get<IMyCapability>("my-provider");

// Or without throwing.
if (registry.TryGet<IMyCapability>("my-provider", out var found)) { /* ... */ }
```

Keys come from an `ICredentialSource`, a Strategy you can replace. `EnvironmentCredentialSource` reads environment variables for development. A key is an `AiApiKey`, which hides its value in `ToString` and in every message, so it never reaches a log or an exception. Failures are reported as an `AiError` with one of the same kinds (`RateLimited`, `Authentication`, ...) for every provider. The package contains no network code; each service is its own package.

### Chat requests

A provider that can chat implements `IAiChatProvider`. A request holds the model, the messages and the shared settings; settings only one provider understands go in `Options`, and every other provider ignores them:

```csharp
var credentials = new EnvironmentCredentialSource(new Dictionary<string, string> { ["openrouter"] = "OPENROUTER_API_KEY" });
registry.Register(new OpenRouterProvider(new HttpClient(), credentials));

var chat = registry.Get<IAiChatProvider>("openrouter");
var response = await chat.CompleteAsync(new AiChatRequest("openai/gpt-4o-mini", [AiChatMessage.User("Hello")])
{
    Options = [new OpenRouterOptions { FallbackModels = ["anthropic/claude-haiku-4.5"] }],
});

Console.WriteLine($"{response.Text}: {response.Usage.TotalTokens} tokens, cost {response.Usage.Cost}");
```

### Streaming

A provider that can stream implements `IAiStreamingProvider`. `StreamAsync` returns the reply as events while the model writes it. An `AiStreamEvent` is a `[Union]` struct, so creating and matching events allocates nothing, and the compiler checks that a `switch` handles every case. Text points into a buffer that the stream reuses, so use it before asking for the next event, or copy it with `ToString()`:

```csharp
var streaming = registry.Get<IAiStreamingProvider>("openrouter");

await foreach (var item in streaming.StreamAsync(request, cancellationToken))
{
    switch (item)
    {
        case AiTextDelta text: Append(text.Text.Span); break;
        case AiReasoningDelta reasoning: ShowThinking(reasoning.Text.Span); break;
        case AiToolCallDelta call: collector.Add(call); break;
        case AiUsage usage: ShowCost(usage.Cost); break;
        case AiCompleted done: Finish(done.FinishReason); break;
        case AiFailed failed: ShowError(failed.Error); break;
        case null: break;
    }
}
```

The stream ends with `AiCompleted` or `AiFailed`. A request the provider refuses before the reply starts (a bad key, no credit) throws an `AiException`, as `CompleteAsync` does; a failure after the reply has started arrives as `AiFailed`, because the status is already 200. Cancelling the token, or leaving the loop early, closes the connection.

```mermaid
flowchart LR
    A[bytes of the response] --> B[find a line]
    B --> C{kind}
    C -- ": comment" --> B
    C -- "data: JSON" --> D[Utf8JsonReader]
    C -- "data: DONE" --> E[usage, then completed]
    D --> F[text, reasoning, tool call deltas]
    D --> G[error: failed]
    D --> H[usage and finish reason are held back]
    H --> E
```

### The model catalog

`ListModelsAsync` returns the models a provider offers as `AiModel` values: the ID, display name, context length and maximum output, the `InputModalities` and `OutputModalities`, the `Pricing` per million tokens and the `Capabilities` flags. A UI reads the flags to disable what a model cannot do:

```csharp
var models = await chat.ListModelsAsync();
var model = models.First(m => m.Id == selectedId);

attachImageButton.IsEnabled = model.Supports(AiCapabilities.Vision);
toolsToggle.IsEnabled = model.Supports(AiCapabilities.Tools);
jsonSchemaToggle.IsEnabled = model.Supports(AiCapabilities.StructuredOutput);
```

For OpenRouter, the flags come from the catalog: `tools`, `structured_outputs` and `reasoning` in the supported parameters, an image in the input modalities for `Vision`, and text in the output modalities for `Streaming`. A model whose price depends on the host that serves it, such as `openrouter/auto`, has `Pricing` of `null`.

The provider keeps the list for `OpenRouterProviderOptions.ModelCacheDuration` (one hour by default; `TimeSpan.Zero` never caches), so a UI can call `ListModelsAsync` every time it needs the list. Calls that overlap are answered by one request, a failed request is not kept, and `ClearModelCache()` makes the next call read the catalog again, even when a request is already running.

A failure is thrown as an `AiException` whose `Error.Kind` is the same for every provider. `Gooey.Ai.OpenRouter` points at OpenRouter by default; give it another `BaseAddress` for any service that speaks Chat Completions.

```mermaid
sequenceDiagram
    participant App
    participant P as OpenRouterProvider
    participant C as ICredentialSource
    participant O as OpenRouter
    App->>P: CompleteAsync(request)
    P->>C: GetKeyAsync("openrouter")
    P->>O: POST /chat/completions (Bearer key)
    O-->>P: reply, usage, cost
    P-->>App: AiChatResponse
```

