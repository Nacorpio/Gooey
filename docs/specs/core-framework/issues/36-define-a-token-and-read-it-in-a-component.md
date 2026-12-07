# 36: Define a Token and read it in a Component

Status: resolved
Type: task
Blocked by: None (can start immediately)

**What to build:** the first slice of M5 (Styling): a Token is declared once with a name, a value type and a default, a Component reads it, and a Box is drawn in the Token's color. Themes, Variants and states build on this ticket.

- [x] A Token has a name, a value type and a default. Names are stable and documented, since Token names and types are a public contract (ADR-0014). Types cover at least color, length, duration, font and number.
- [x] A Token registry holds every declared Token, so a schema can be generated from it later; declaring two Tokens with one name fails with an error that names the Token.
- [x] A Component reads a Token through the Environment with public API and no reflection, and gets the default when no Theme sets it.
- [x] Reading a Token allocates nothing after the Component is mounted.
- [x] A headless test draws a Box whose fill comes from a color Token and checks the drawn color.
- [x] Public API has XML documentation in the style of `AGENTS.md`, and the guide `docs/humans/06-styling-and-themes.md` shows the real API for declaring and reading a Token.

## Comments

- Tests go through the public API only. The seams under test are `TokenRegistry.Declare` with `Token<T>`, and `ComponentSetup.Read`.
- Public API: `TokenRegistry` (`Declare<T>`, `Tokens`), `Token<T>` (`Name`, `Default`, `Description`), `IToken` for tools that list Tokens of every type, and `ComponentSetup.Read<T>`.
- `Read` returns the Token's default for now. Ticket 37 makes it read the Environment's Theme without changing the signature.
- Names are segments of `a` to `z`, digits and hyphens, separated by single dots. A static registry is not provided on purpose: the Gooey Theme (components 01) will declare the built-in Tokens in one registry it owns.
- The window tests use a fake font system, so they also run where Windows fonts do not exist, as in `PositioningTests`.
