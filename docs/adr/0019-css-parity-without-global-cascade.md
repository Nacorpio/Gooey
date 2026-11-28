---
status: accepted
---

# What CSS can do, without the global cascade

Gooey matches what CSS can lay out and draw: flexbox and grid layout, relative, absolute, fixed and sticky positioning, overflow and scrolling, stacking order, borders, corner radii, shadows, gradients, opacity, transforms, filters and blur, backdrop filters, clip paths, blend modes, the full range of text styling, responsive design, variables (as Tokens) and transitions and animations (ADR-0009). Layout also has a public measure-and-arrange protocol, so Extensions and games can add layouts, and virtualization is part of that protocol instead of a special case.

What Gooey does not take from CSS is the global cascade: there are no selectors that let a Style anywhere in the app change any Element, such as `.chat .message:hover`. A global cascade makes appearance hard to predict, slower to resolve, and hard for an LLM to reason about (ADR-0013). Gooey offers its useful parts instead:

- **State selectors per Part**: hover, pressed, focused, disabled and inactive window.
- **Style Variants** chosen by name, defined by the Component's author and styled by Themes.
- **Scoped Themes** for subtrees (ADR-0014).
- **Inheritance only for text properties**, such as font and color, as in CSS.

## Responsive design

Container queries are the primary tool: a Component adapts to the size of its container, so a Card behaves the same in a narrow sidebar and in a narrow window. Window-size queries exist for app-level layout. Breakpoints are Tokens, so a Theme can tune them. Queries are evaluated when sizes change, never per frame (ADR-0005).

## Right-to-left languages

The layout and Style APIs use logical directions (start and end) instead of physical ones (left and right) from version 1, such as `Padding.Start` instead of `Padding.Left`, so Arabic and Hebrew can mirror the layout. Mirroring itself can be completed later; the API shape cannot change after 1.0 without breaking every user (ADR-0023).

Note (2026-11-28): ADR-0027 defines the color model behind CSS colors and gradients: four floats in extended sRGB, blending in gamma sRGB, and gradients interpolated in OKLab by default.

Note (2026-11-28): `docs/specs/text-display-helpers/spec.md` adds `text-overflow: ellipsis` and `line-clamp`, and a public `ITruncationStrategy` that runs in the layout pass for modes CSS lacks (Start, Middle, Path).
