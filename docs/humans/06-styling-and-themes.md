# 06 Styling and Themes

Gooey can lay out and draw what CSS can (ADR-0019), but it has no global cascade: no selector anywhere in the app can change any Element. Appearance comes from a small set of layered, predictable tools.

## From Token to pixel

```mermaid
flowchart LR
    Theme["Theme (JSON or C#)<br/>Token values, base Theme,<br/>light / dark / high contrast"] --> Tokens["Tokens<br/>accent, spacing.2, radius.md, font.body"]
    Tokens --> Styles["Styles per Part and state<br/>Button.Root:hover uses accent.hover"]
    Variants["Style Variants<br/>primary, secondary, danger"] --> Styles
    Styles --> Tables["Flat Style tables<br/>built once, when the Theme<br/>or the Element is created"]
    Tables --> Element["Element<br/>holds a table index"]
    State["Interaction state change<br/>idle to hover"] --> Element
    Element --> Draw["Renderer reads the row<br/>at the current index"]
```

The work happens on the left side, once. During a frame the renderer only reads a row from a table. A hover changes one index, and nothing is resolved again (ADR-0005).

## The layers of customization, cheapest first

| Layer | Changes | Example |
| --- | --- | --- |
| Token | One value used everywhere | Make the accent color green |
| Theme | A whole set of Tokens, for the app or a subtree | A dark Theme; a game HUD Theme |
| Style Variant | A named look of a Component | `danger` Button |
| Style per Part | One Part in one state | Button Label is bold when pressed |
| Slot | The content of a place in a Component | An avatar in the Chat Message's Leading Slot |
| Custom Visual | How a whole Component draws | A hand-drawn Button |
| Behavior or Interceptor | How it reacts | A Button that confirms before invoking |
| New Component | Everything | Built from the same primitives as the built-in ones |

## Density

Users choose how much space the UI uses: compact, normal or roomy. Density is an axis of the Theme next to light and dark: the Theme defines spacing Tokens per Density, and Components that read spacing through Tokens follow automatically. Text size does not change, hit targets never shrink below the accessibility minimum, and changing Density rebuilds the Style tables once. Compact, normal and roomy are only the built-in Densities: apps, Extensions and Themes can register new ones (for example "ultra compact" for data grids), each based on an existing Density with a scale or explicit Token values, so every Theme can resolve it. The spec is in `docs/specs/density/spec.md`.

```mermaid
flowchart LR
    User["User picks Compact"] --> Command["view.density Command"]
    Command --> Theme["Theme resolves spacing Tokens<br/>for Compact (for example x0.75)"]
    Theme --> Tables["Style tables rebuilt once"]
    Tables --> Layout["One layout pass"]
    Layout --> More["More rows fit on screen"]
```

### Marking, scaling and choosing a Density

A Token follows Density only when its registry marks it. Spacing and control heights are marked; borders, focus rings and the hit target minimum are not, so no Density shrinks them. A marked Token can name a least value, which the scaled value never goes below.

```csharp
registry.ScaleWithDensity(space4);                        // 8 becomes 6 at compact and 10 at roomy.
registry.ScaleWithDensity(controlHeight, hitTargetMinimum); // 28 becomes 24, not 21, at compact.
```

A Theme sets what a Density does. The built-in multipliers are `0.75` for compact and `1.25` for roomy; a Theme changes one with `WithDensityScale`, or sets one Token outright for one Density, which wins over the multiplier. A Theme that inherits from another uses its multipliers and values. A `Density` made with a new name and never registered scales by `1` until a Theme gives it a multiplier.

### Registering a Density

`registry.Densities` holds the three built-in Densities and every one an app, Extension or Theme registers. A Density is data: a stable name, a display name, the Density it is based on, a scale and explicit Token values.

```csharp
var result = registry.Densities.Register(new DensityDefinition("ultra-compact", "Ultra compact")
{
    BasedOn = Density.Compact,
    Scale = 0.6f,
    Overrides = { ["size.control-height"] = 26f },
});
```

Every Theme resolves a registered Density, including a Theme made before it: the value is the explicit value of the Density, else the base's value times the scale (never below the Token's least value). A Theme can still tune it with `WithDensityScale` or `With(density, token, value)`, and a Theme that retunes a base changes every Density built on it. Registering never throws for a bad definition: `result.Messages` names each problem (an unknown Token, a value below an accessibility minimum, a cycle in the bases, a wrong type or a duplicate name), and an invalid Density resolves as its base, or as normal when its base is missing or loops back.

```csharp
var theme = GooeyTheme.Theme
    .WithDensityScale(Density.Compact, 0.6f)
    .With(Density.Roomy, GooeyTokens.Space4, 12f);

var density = new Signal<Density>(Density.Normal);
var environment = EnvironmentValues.Empty.WithTheme(theme).WithDensity(density);

density.Value = Density.Compact;   // Every Component that watches a marked Token updates in one layout pass.
```

`setup.ProvideDensity(Density.Compact)` gives a subtree its own Density, such as a message list in a normal window. `setup.Read` and `setup.Watch` use the nearest Density, so a Component needs no code for it. A change writes only the Signals whose value changed, and allocates nothing once the Components are mounted.

## Declaring and reading a Token

A Token is declared once, with a name, a default and a one-sentence description, in a `TokenRegistry`. Names are lowercase and dotted (`color.accent`, `space.2`), and a name and its type are a public contract, because a Theme sets a Token by name (ADR-0014). A Token can hold any non-null type: a `Color`, a `float` length, a `TimeSpan` duration, a `Font` or a number.

```csharp
var registry = new TokenRegistry();
var accent = registry.Declare("color.accent", new Color(0.18f, 0.49f, 0.2f), "The color of the one accent.");

static Element Swatch(ComponentSetup setup, Token<Color> token) =>
    setup.AddBox(new Rect(0f, 0f, 8f, 8f), setup.Read(token));
```

`Read` allocates nothing and returns the Token's default until a Theme sets it. Declaring a name twice, or a name that is not lowercase and dotted, fails with a message that names the Token. `registry.Tokens` lists every Token, which is what the schema of a Theme is generated from.

## Themes inherit and override Tokens

A `Theme` is a set of Token values. It names a base Theme and overrides only some Tokens; every other Token takes the base value, so a Token that a later Gooey version adds reaches every existing Theme without breaking it (ADR-0014). A Theme never changes: `With` and `Derive` make a new one.

```csharp
var baseTheme = Theme.Create(registry);                 // Sets no Token: every Token has its default.
var rounded = baseTheme.Derive().With(radius, 10f);     // Inherits from baseTheme, overrides one Token.

using var window = new Window(platform, gpu, new WindowOptions("App", size)
{
    Environment = EnvironmentValues.Empty.WithTheme(rounded),
});
```

```mermaid
flowchart LR
    Base["baseTheme<br/>accent, radius.md = defaults"] --> Rounded["rounded<br/>radius.md = 10"]
    Rounded --> Table["Flat table<br/>one slot per Token"]
    Table --> Read["setup.Read(radius)<br/>an array read, no allocation"]
```

A Theme resolves once, when it is made: it keeps a flat table with one slot for each Token, with the values of its base already copied in. `setup.Read(token)` takes the nearest Theme from the Environment (`WithTheme`) and reads one slot, with no search by name and no allocation (ADR-0005). Without a Theme in the Environment every Token reads its default, so an app that provides none still draws. Overriding one Token changes only the Elements that read it. A value of the wrong type is refused with a message that names the Token and both types, and a Token that another `TokenRegistry` declared is refused by name.

## Theme Variants: light, dark and high contrast

One Theme can set a Token for every Variant, and for one Variant only. A Token reads, in order: the value the Theme sets for the Variant, the value it sets for every Variant, what the base Theme gives in that Variant, and then the Token's default. A Variant the Theme does not define reads what its base Theme gives for it.

```csharp
var theme = Theme.Create(registry)
    .With(border, Color.Gray)                           // Every Variant.
    .With(ThemeVariant.Light, surface, Color.White)
    .With(ThemeVariant.Dark, surface, new Color(0.1f, 0.1f, 0.1f));

var variant = new Signal<ThemeVariant>(ThemeVariant.Light);   // The platform's setting goes in here.
var environment = EnvironmentValues.Empty.WithTheme(theme).WithThemeVariant(variant);
```

A Theme resolves every Variant it defines when it is made, so switching the Variant rebuilds nothing: it writes the `Signal<ThemeVariant>`. A Component follows a Token with `Watch`, and binds the Signal it returns to an Element property:

```csharp
static Element Panel(ComponentSetup setup, Rect bounds)
{
    var box = setup.AddBox(bounds, Color.Black);
    box.BindFill(setup.Watch(Surface));      // Follows the Theme and the Variant; the Component runs once.

    return box;
}
```

```mermaid
flowchart LR
    Write["variant.Value = Dark"] --> Watch["Watch(surface)<br/>reads one slot"]
    Watch -- "value changed" --> Redraw["Only this Box is redrawn"]
    Watch -- "same value" --> Nothing["Nothing happens<br/>(border is the same in light and dark)"]
```

Without a Variant in the Environment, a Component reads the light Variant.

## Scoped Themes for a subtree

A Component can give its subtree another Theme or Variant, such as a game HUD inside an app. The nearest one wins, and sibling subtrees are not affected.

```csharp
static Element Hud(ComponentSetup setup, Rect bounds)
{
    setup.ProvideTheme(static theme => theme.Derive().With(HudTokens.Accent, Color.White));  // Made from the enclosing Theme.
    setup.ProvideThemeVariant(ThemeVariant.Dark);                                            // Dark, whatever the app uses.

    return setup.AddBox(bounds, setup.Read(HudTokens.Accent));
}
```

The function runs when the Theme is provided and again each time the enclosing Theme is replaced (write the `Signal<Theme>` that `WithTheme` took), never per frame. The scoped Theme follows the enclosing one where it inherits, and keeps its own value where it overrides. `ProvideTheme(theme)` with a ready-made Theme instead hides the enclosing one.

## Styles per Part and state

A Part is a named region of a Component, such as a Button's Root or Label. A `PartStyle` says what the Part looks like as Tokens: a fill, a corner radius, a text color and a font, for idle and for each `InteractionState` (hover, pressed, focused, focus-visible, disabled, inactive window). It is declared once, in a static field, and shared by every Element of the Part.

```csharp
static readonly PartStyle ButtonRoot = PartStyle.Create("Button.Root")
    .WithFill(Tokens.Surface)
    .WithFill(InteractionState.Hover, Tokens.SurfaceHover)
    .WithFill(InteractionState.Pressed, Tokens.SurfacePressed)
    .WithFill(InteractionState.Disabled, Tokens.SurfaceDisabled)
    .WithCornerRadius(Tokens.RadiusMd);

static Element Button(ComponentSetup setup, Rect bounds)
{
    var box = setup.AddBox(bounds, Color.Black);
    var styler = setup.Style(box, ButtonRoot);   // Applies the idle Style now.

    return box;                                   // A Behavior sets styler.State from input.
}
```

States combine, and for each property alone the state with the highest priority that sets it wins, from highest down: disabled, pressed, hover, focused, inactive window. A state sets only the properties it names, so a pressed Button keeps the corner radius of idle. A disabled Part looks disabled whatever else is set.

```mermaid
flowchart LR
    Part["PartStyle<br/>Tokens per state"] --> Resolve["Resolve(Theme, Variant)<br/>once per Theme and Variant"]
    Resolve --> Table["PartStyleTable<br/>32 flat rows, shared by<br/>every Element of the Part"]
    State["styler.State = Hover"] --> Row["Read row 1"]
    Table --> Row
    Row --> Element["Write Fill, CornerRadius<br/>only what changed redraws"]
    Theme["Theme or Variant changes"] --> Resolve
```

Building a table is the only work, and it happens when a Theme or Variant is first asked for, not per Element and never per frame: a thousand Buttons share one table, and a Theme change builds one. A state change reads one row and writes the properties of one Element, so it allocates nothing and damages only that Element. There are no selectors that reach other Elements (ADR-0019): a Part Style describes only its own Part.

## Style Variants

A Style Variant is a named look of a Component, such as primary or danger. The Component's author declares which exist, and each Theme decides how they look, so a Theme can restyle a Variant without any code.

```csharp
public static class ButtonVariants
{
    public static StyleVariant Danger { get; } = new("danger");   // The IDE lists them; a typo does not compile.
}

static readonly PartStyle ButtonRoot = PartStyle.Create("Button.Root")
    .WithFill(Tokens.Surface)
    .WithFill(InteractionState.Hover, Tokens.SurfaceHover)
    .WithVariant(ButtonVariants.Danger, static variant => variant
        .WithFill(Tokens.DangerSurface)                       // button.danger.surface
        .WithFill(InteractionState.Hover, Tokens.DangerHover));

var styler = setup.Style(box, ButtonRoot, ButtonVariants.Danger);
styler.Variant = StyleVariant.Default;                           // Chosen when created, or changed later.
```

A Variant only names Tokens; the Theme sets them (`theme.With(Tokens.DangerSurface, red)`), and Themes and Extensions can define more Variants than a Component exposes. A Variant replaces the properties and states it sets. Everything it leaves out, and every Variant a Theme does not style (or no Theme at all), keeps the Component's default look. A Variant the Part does not declare is reported once through `StyleDiagnostics.Reported`, with the Part and Variant names, and the default look is used.

A Variant is part of the table lookup: Parts in one Variant share one `PartStyleTable`, so choosing a Variant reads a cached table and writes the properties that changed, and nothing is resolved per frame.

## Inherited text properties

As in CSS, the font and the text color inherit down the tree, and nothing else does. An Element sets them for the Texts below it, and a Text takes the value of the nearest Element above it that sets one, for each value alone.

```csharp
var card = window.AddBox(bounds, Color.White);
card.TextFont = new Font("Segoe UI", 14f);
card.TextColor = new Color(0.1f, 0.1f, 0.1f);

var title = card.AddText(origin, "Inbox");                          // Takes both from the card.
var warning = card.AddText(origin, "Full", new Font("Segoe UI", 14f), Color.Red);   // Own values: the card never changes them.
title.Color = Color.Blue;                                           // Gives the Text a color of its own...
title.ResetColor();                                                 // ...until it takes the card's again.
```

```mermaid
flowchart TB
    Window["Window"] --> Card["Card<br/>TextFont, TextColor"]
    Card --> Title["Text (inherits both)"]
    Card --> Inner["Box<br/>TextColor = red"]
    Inner --> Note["Text (own font from Card,<br/>color from Inner)"]
    Card --> Warning["Text with own values<br/>(never changes)"]
```

Values are resolved when a Text is created and when a value above it changes: setting `TextColor` walks the Texts below that read it once, passes over subtrees that set a value of their own, and allocates nothing. Only those Texts are redrawn. Clearing a value (`null`) hands the Texts the one from further up; a Text with no color above it is black, and a Text with no font above it is refused with a message that names `TextFont`. Fill, corner radius and size do not inherit.

## Example

A Button of the Gooey Theme, in the `danger` Style Variant, that runs a Command. `ButtonVariants` lists the Variants, so a typo does not compile, and a Theme that inherits from the Gooey Theme restyles them by setting Tokens (see [12 Built-in Components](12-built-in-components.md)).

```csharp
var theme = GooeyTheme.Theme.Derive().With(GooeyTokens.Accent, CssColor.ParseColor("#2E7D32")).With(GooeyTokens.RadiusMd, 10f);
var environment = EnvironmentValues.Empty.WithTheme(theme);

window.Mount(Button.Create, new ButtonProps("Delete") { Variant = ButtonVariants.Danger, OnInvoke = CommandInvocation.Of<DeleteMessage>() });
```

### Focus and focus-visible

An Element that has focus gets `InteractionState.Focused`. The focus ring is drawn for `InteractionState.FocusVisible` only, which the `Focusable` Behavior sets together with `Focused` when the keyboard was used last (or the Element takes text), as `:focus-visible` does in CSS. A click therefore focuses a Button without drawing a ring, and Tab draws one. Both states follow the usual priority: `FocusVisible` wins over `Focused`, which wins over `InactiveWindow`, and `Disabled`, `Pressed` and `Hover` win over all three.

## The Gooey Theme

Every built-in Component is styled by the Gooey Theme, which ships in `Gooey.Components` and which other Themes inherit from. It is neutral and dense, in the spirit of Linear, Radix and shadcn: muted surfaces, one accent color, thin borders, small radii and a strong focus ring. It is the same on every operating system, and it defines light, dark and high-contrast Theme Variants.

```csharp
// A Theme that changes one Token. Only what reads color.accent is restyled.
var forest = GooeyTheme.Theme.Derive().With(GooeyTokens.Accent, CssColor.ParseColor("#2E7D32"));

var environment = EnvironmentValues.Empty.WithTheme(forest);
```

`GooeyTokens` declares every Token and owns the registry, so an app or Extension that adds a Token declares it in `GooeyTokens.Registry`, and Themes that inherit from the Gooey Theme can set it. A Theme file names it as its base: `{ "base": "gooey" }`.

```mermaid
flowchart LR
    Tokens["GooeyTokens<br/>names, types, defaults"] --> Loader["ThemeLoader<br/>validation, contrast"]
    File["GooeyTheme.json<br/>colors per Variant"] --> Loader
    Loader --> Gooey["GooeyTheme.Theme"]
    Gooey -->|"Derive()"| Custom["Your Theme"]
    Gooey --> Components["Built-in Components"]
```

The Gooey Theme is data: its colors are a JSON file in the package, loaded by the same `ThemeLoader` as any Theme, so it passes the same checks, including the contrast of every text and background pair in every Variant. `GooeyTheme.ReadJson()` gives you the file as a starting point for your own.

| Group | Names start with | What they hold |
| --- | --- | --- |
| Color roles | `color.` | `background`, `surface`, `surface-raised`, `overlay`, `border`, `border-strong`, the `text` family, `accent` with `-hover`, `-pressed`, `-subtle` and `-text`, `danger`, `success` and `warning` with their `-text` colors, `control` with its states, `selection` and `focus-ring`. |
| Spacing | `space.` | A scale from `space.0` to `space.8`, in pixels, for the normal Density. |
| Sizes | `size.` | Control height, the hit target minimum, icon size, border width and focus ring width. |
| Radii | `radius.` | `none`, `sm`, `md`, `lg` and `full`. |
| Type ramp | `font.` | `caption`, `body`, `subtitle`, `title`, `heading`, `mono` and `icon`, the icon font that a Theme can replace to change the icon set. |
| Elevation | `elevation.` | `low`, `medium` and `high`, each with an offset, a blur and a color. |
| Motion | `motion.` | `fast`, `normal` and `slow` durations. |

A Component reads a role such as `color.accent` and never a color, so a Theme restyles it by setting Tokens only. Colors are chosen per Variant; the other Tokens are the same in every Variant. Spacing and sizes are given for the normal Density: a Density scales the `space.` steps and the control heights, and never the hit target minimum, the borders or the focus ring (see `docs/specs/density`).

Token names and types are a public contract: renaming one breaks every custom Theme, so a rename needs a deprecation path. Each Token has XML documentation that says what it is for.

## Restyling costs nothing per frame

A state change, a Style Variant change, a Theme Variant switch and a Theme replacement restyle every Part that follows them without allocating: the tables of a Theme are built once, and each Part swaps an index and writes only the values that differ. This is held by three checks:

- `StyleAllocationTests` restyles 5,000 Boxes in two Style Variants and asserts 0 bytes on the UI thread.
- The `--styles` mode of `Gooey.Scenarios` does the same on Direct3D 12 and adds the bytes of the render thread, which CI runs on every pull request.
- `StyleBenchmarks` in `benchmarks/Gooey.Benchmarks` times each change and gates its allocation at 0 bytes. Resolving a new Theme into tables allocates by nature, so it has a limit of its own in `eng/performance-baselines.json`.

## Themes as JSON files

A Theme is data that can be loaded at runtime, even under NativeAOT: apps, Extensions, users and LLMs can all write one. A file names an optional `base` Theme, sets Token values for every Theme Variant in `tokens`, and for one Variant in `variants`. It loads into the same data as a Theme built in code.

```json
{
  "name": "forest",
  "base": "gooey-light",
  "tokens": {
    "color.accent": "#2E7D32",
    "radius.md": 10,
    "font.body": { "family": "Inter", "size": 15 },
    "motion.fade": "200ms"
  },
  "variants": {
    "dark": { "color.accent": "#66BB6A", "color.surface": "#101810" }
  }
}
```

```csharp
var loader = new ThemeLoader(registry);
var result = loader.Load(File.ReadAllText("forest.theme.json"), name => themes.GetValueOrDefault(name));

foreach (var message in result.Messages)
    Console.WriteLine(message);

var environment = EnvironmentValues.Empty.WithTheme(result.Theme);   // The loaded Theme, or its base when it is invalid.
```

```mermaid
flowchart LR
    File["Theme file (JSON)"] --> Loader["ThemeLoader"]
    Loader --> Check{"Unknown Tokens?<br/>Wrong types?<br/>Contrast below minimum?"}
    Check -->|"none"| Theme["Theme<br/>(base + file values)"]
    Check -->|"any"| Base["Base Theme<br/>+ a message for each problem"]
```

Loading checks the whole file and reports every problem at once, each naming its Token. An invalid file never throws and never takes effect: the result holds the base Theme, and each message also goes to `StyleDiagnostics`:

```text
The Token 'radius.mdd' is not declared.
The Token 'radius.md' has an invalid value: A number is expected.
The Token 'color.text' on 'color.surface' in the Theme Variant 'dark' has a contrast of 1.12:1, below the minimum of 4.5:1.
```

- **Types.** `Color` is any CSS color text, a number is a `float`, `double` or `int`, a `TimeSpan` is milliseconds or text such as `"200ms"` or `"0.2s"`, and a `Font` is an object with `family` and `size`. A Token of another type needs a converter: `loader.Converters.Add(new MyConverter())`. Converters are written by hand, so loading needs no reflection.
- **Contrast.** The registry says which text Token sits on which background Token: `registry.RequireContrast(text, surface)` (4.5 by default). A pair is judged in the light, dark and high-contrast Variants and in any Variant the file names, but only where the file changes one of its colors, so a problem in the base Theme is not blamed on the file.
- **Schema.** `ThemeSchema.Generate(registry)` makes a JSON schema of the file from the registry, so editors can complete it and an LLM can write a Theme from it. A Token declared later appears in the next schema.
- **Comments and trailing commas** are allowed in a Theme file.

### Editing a Theme file in a running app

In a debug build, `ThemeFileWatcher` reloads a Theme file when it is saved, so the window restyles without a restart:

```csharp
var theme = new Signal<Theme>(loader.Load(File.ReadAllText(path)).Theme);
using var watcher = ThemeFileWatcher.Watch(path, loader, theme);

window.Environment = EnvironmentValues.Empty.WithTheme(theme);
```

```mermaid
sequenceDiagram
    participant Editor
    participant Watcher as ThemeFileWatcher
    participant Loader as ThemeLoader
    participant Window
    Editor->>Watcher: save (after a short pause)
    Watcher->>Loader: Load(file)
    alt valid
        Loader-->>Watcher: Theme
        Watcher->>Window: Signal<Theme> write (queued to the next frame)
        Window->>Window: tables built once, only changed values redrawn
    else invalid
        Loader-->>Watcher: problems named by Token
        Watcher-->>Editor: reported, last valid Theme stays
    end
```

The Signal write is queued to the frame boundary like any write from another thread. Each Part that follows the Theme swaps to the tables of the new Theme, which are built once, and writes only the values that differ, so an Element whose values did not change is not redrawn. `Watch` returns `null` and watches nothing where Hot Reload is off, so a release build holds no file watcher and trimming and NativeAOT remove its code.

## Colors

Every color in Gooey is a `Color`: four `float`s in extended sRGB, gamma-encoded as in CSS, with straight alpha (ADR-0027). Values outside 0 to 1 hold wide-gamut colors, and no conversion clips them. A `Color` converts to and from six Color Spaces, so you can edit a color in the space that suits the job:

```mermaid
flowchart LR
    Color["Color<br/>extended sRGB"] <--> Linear["LinearSrgb"]
    Color <--> P3["DisplayP3"]
    Color <--> Hsl["Hsl"]
    Color <--> Hsv["Hsv"]
    Color <--> OkLab["OkLab"]
    OkLab <--> OkLch["OkLch"]
```

```csharp
var accent = new Color(0.18f, 0.49f, 0.2f);

// Make it lighter without changing its hue: edit lightness in OKLCH.
var lighter = (accent.ToOkLch() with { L = 0.8f }).ToColor();

// A Display P3 red is outside sRGB; its red channel is above 1.
var vivid = new DisplayP3(1f, 0f, 0f).ToColor();
```

Each space is a small struct with a `ToColor()` method; `Color` has the matching `To…()` methods. OKLab gradients come in a later ticket of the color spec.

### Keeping the space an author wrote

A `Color` forgets the space it came from. An `AuthoredColor` keeps it: it is one of `Color` (sRGB), `DisplayP3`, `Hsl`, `Hsv`, `OkLab` or `OkLch`, and a `switch` over it is checked for exhaustiveness. It allocates nothing, so it can be used where colors are read, and `Color` stays what Elements and Styles store.

`CssColor` reads and writes CSS Color 4 syntax and keeps the space:

```csharp
var written = CssColor.Parse("oklch(70% 0.1 200)");    // An OkLch case, with 0.7, 0.1 and 200.
CssColor.Format(written);                                // "oklch(0.7 0.1 200)", as written.
CssColor.Format(new Color(0.2f, 0.4f, 0.6f));            // "#369", the shortest exact string.

var color = CssColor.ParseColor("hsl(210 50% 40% / 80%)");   // A Color, for drawing.
if (!CssColor.TryParse("rgb(1 2)", out _, out var error))
    Console.WriteLine(error);                            // "The color has 2 components, and 3 are expected."
```

It reads hex of 3, 4, 6 and 8 digits, `rgb()`, `hsl()`, `oklab()`, `oklch()` and `color()` with `display-p3` or `srgb`, in the legacy syntax with commas and the modern syntax with spaces and a slash, with `deg`, `grad`, `rad`, `turn` and `none`. Color names are not read. Text that is not a color is refused with a message that names the problem, never read as a wrong color. Like CSS, `rgb()` and the alpha are clamped to 0 to 1; `color()` and the other functions are not, so wide-gamut values survive. Writing gives the fewest digits that read back as the same `float`s: hex when every channel is an 8-bit value, `rgb()` with decimals for another sRGB color, `color(srgb …)` outside the gamut, and the function of the space for the others. CSS has no hue, saturation and value, so an `Hsv` is written as sRGB.

### Contrast

`Contrast` is the one calculation that the Contrast Checker, the Contrast Overlay and Theme validation share. Colors are taken as they display: channels outside 0 to 1 are clipped, and a text color with an alpha is first composited over the background in gamma sRGB. The background is treated as opaque.

```csharp
var text = CssColor.ParseColor("#767676");

var wcag = Contrast.Wcag(text, Color.White);
Console.WriteLine($"{wcag.Ratio:F2}:1");                  // 4.54:1, the same with the colors swapped.
Console.WriteLine(wcag.PassesAaForNormalText);            // True, needs 4.5.
Console.WriteLine(wcag.PassesAaaForLargeText);            // True, needs 4.5. AAA for normal text needs 7.

var lc = Contrast.Apca(text, Color.White);                // 71.57: positive for dark text on a light background.
```

`Wcag` is the standard (WCAG 2.2), and its ratio is not rounded before it is compared with a threshold. `Apca` is **informational**: APCA is a candidate for WCAG 3 and not yet a standard, so nothing should fail on it alone. It gives a signed Lc (negative for light text on a dark background) that depends on which color is the text, and it is 0 when two colors are too close to tell apart.

### The Color Picker model

`ColorPickerModel` in `Gooey.Components` is everything a Color Picker does that does not need drawing or input: the color it holds, its channels, its area and its Undo Stack steps. The drawn Component binds to it.

```csharp
var undo = new UndoStack();
var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f), undo);

picker.SetChannel(1, 0f);               // A slider: one channel of the case it holds.
picker.SetChannel(1, 0.6f);             // The hue is still 210, because nothing went through Color.

picker.SwitchSpace(ColorSpace.OkLch);   // Converts. The color stays the same, and it is not an undo step.

picker.BeginDrag();
picker.SetArea(0.8f, 0.5f);             // On every pointer move: no step and no allocation.
picker.EndDrag();                       // One step, back to where the drag started.

picker.StepArea(1, 0, large: true);     // Shift+Right: ten percent of the range.
picker.TrySetText("rgb(255 0 0 / 50%)"); // A pasted value, written in the picker's space.
```

```mermaid
flowchart LR
    View["Area, sliders, inputs"] --> Model["ColorPickerModel"]
    Model --> Held["Current: Signal&lt;AuthoredColor&gt;"]
    Model -- "one step per change,<br/>one per drag" --> Undo["UndoStack"]
    Held --> Preview["Preview: Original and Current"]
    Held --> Value["Text: CSS string for the Value pattern"]
```

The area is the plane of the two channels that the hue slider does not edit: saturation across and value up in HSV, chroma across and lightness up in OKLCH. `AreaX` and `AreaY` are fractions of those channels' ranges, so a view maps them to pixels. The model does not draw, read pointer or keyboard events, or expose Automation yet: those wait for the input and Automation milestones.
