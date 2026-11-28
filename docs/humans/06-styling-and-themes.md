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

## Example

```csharp
// Planned API.
var theme = Theme.FromBase(Themes.Default) with
{
    Tokens =
    {
        ["color.accent"] = Color.Parse("#2E7D32"),
        ["radius.md"] = 10,
    },
};

Button.Create(new() { Label = "Delete", Variant = "danger", OnInvoke = Commands.Message.Delete });
```

A Theme is data that can be loaded at runtime, even under NativeAOT. It is checked on load: unknown Tokens, wrong value types and text that fails WCAG contrast are reported by name, and an invalid Theme falls back to its base (ADR-0014).
