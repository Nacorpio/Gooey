# 37: Themes inherit and override Tokens

Status: ready-for-agent
Type: task
Blocked by: 36

**What to build:** a Theme is a set of Token values that names a base Theme and overrides only some Tokens (ADR-0014), and an app gives its window a Theme through the Environment.

- [ ] A Theme built in code names a base Theme and overrides some Tokens; a Token it does not set takes the base value, and a Token added in a later Gooey version takes the base value in every existing Theme.
- [ ] An override of one Token restyles only what reads that Token.
- [ ] Setting a Token to a value of the wrong type is refused with a message that names the Token and both types.
- [ ] A Theme resolves once into a flat table of values; reading a Token from the table allocates nothing and does no lookup by name per frame (ADR-0005).
- [ ] The window uses a built-in empty base Theme until an app provides another through `WindowOptions.Environment`.
- [ ] A headless test overrides one Token and observes that only the Elements that read it change.
- [ ] The styling guide in `docs/humans/` explains Theme inheritance.
