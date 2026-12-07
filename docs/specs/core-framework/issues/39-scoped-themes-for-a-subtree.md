# 39: Scoped Themes for a subtree

Status: ready-for-agent
Type: task
Blocked by: 37

**What to build:** a Component provides a Theme to its subtree, such as a game HUD styled differently from its menus (ADR-0014).

- [ ] A Component provides a Theme (and a Variant) to its subtree with the Environment mechanism of ticket 17; the nearest Theme wins and sibling subtrees are not affected.
- [ ] A scoped Theme can name the enclosing Theme as its base, so it overrides only some Tokens.
- [ ] Changing the enclosing Theme restyles the scoped one where it inherits, and not where it overrides.
- [ ] Resolving a scoped Theme happens when it is provided or changes, never per frame.
- [ ] A headless test draws two sibling subtrees with different Themes and checks each.
- [ ] The styling guide explains scoping.
