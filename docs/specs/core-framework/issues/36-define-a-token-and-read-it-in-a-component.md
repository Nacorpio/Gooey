# 36: Define a Token and read it in a Component

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** the first slice of M5 (Styling): a Token is declared once with a name, a value type and a default, a Component reads it, and a Box is drawn in the Token's color. Themes, Variants and states build on this ticket.

- [ ] A Token has a name, a value type and a default. Names are stable and documented, since Token names and types are a public contract (ADR-0014). Types cover at least color, length, duration, font and number.
- [ ] A Token registry holds every declared Token, so a schema can be generated from it later; declaring two Tokens with one name fails with an error that names the Token.
- [ ] A Component reads a Token through the Environment with public API and no reflection, and gets the default when no Theme sets it.
- [ ] Reading a Token allocates nothing after the Component is mounted.
- [ ] A headless test draws a Box whose fill comes from a color Token and checks the drawn color.
- [ ] Public API has XML documentation in the style of `AGENTS.md`, and the guide `docs/humans/06-styling-and-themes.md` shows the real API for declaring and reading a Token.

## Comments

- Tests go through the public API only. The seam under test is the Token registry and the read from a Component's setup.
