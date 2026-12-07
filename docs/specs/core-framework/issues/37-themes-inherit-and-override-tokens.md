# 37: Themes inherit and override Tokens

Status: resolved
Type: task
Blocked by: 36

**What to build:** a Theme is a set of Token values that names a base Theme and overrides only some Tokens (ADR-0014), and an app gives its window a Theme through the Environment.

- [x] A Theme built in code names a base Theme and overrides some Tokens; a Token it does not set takes the base value, and a Token added in a later Gooey version takes the base value in every existing Theme.
- [x] An override of one Token restyles only what reads that Token.
- [x] Setting a Token to a value of the wrong type is refused with a message that names the Token and both types.
- [x] A Theme resolves once into a flat table of values; reading a Token from the table allocates nothing and does no lookup by name per frame (ADR-0005).
- [x] The window uses a built-in empty base Theme until an app provides another through `WindowOptions.Environment`.
- [x] A headless test overrides one Token and observes that only the Elements that read it change.
- [x] The styling guide in `docs/humans/` explains Theme inheritance.

## Comments

- Public API: `Theme` (`Create(TokenRegistry)`, `Derive()`, `With<T>(Token<T>, T)`, `With(IToken, object)`, `Get<T>(Token<T>)`, `Base`). A Theme is provided as `EnvironmentValues.With(theme)`, and `ComponentSetup.Read` uses the nearest one.
- A Theme is bound to the `TokenRegistry` it was created for; a Token of another registry is refused by name. `Token<T>` now knows its registry and its position in it, which is the slot a Theme reads.
- "The window uses a built-in empty base Theme until an app provides another" is met by behavior, not by an object: with no Theme in the Environment, `Read` gives each Token's default, which is what an empty Theme gives. The Gooey Theme (components 01) will be the first real base.
- `With(IToken, object)` is the path ticket 43 uses to load values from JSON; it is where the wrong-type refusal lives, since `With<T>` cannot get the type wrong.
- Each `With` and `Derive` copies a table of one slot per Token, which is startup and Theme-change work, never per-frame work.
- Tests: `ThemeTests` (inheritance, overrides, wrong type, other registry, later-declared Token, zero allocation) and the Theme tests of `TokenTests` (reading through the Environment, only readers change).
