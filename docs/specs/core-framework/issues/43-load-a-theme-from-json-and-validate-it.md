# 43: Load a Theme from JSON and validate it

Status: ready-for-agent
Type: task
Blocked by: 38

**What to build:** a Theme is a JSON document that apps, Extensions, users and LLMs can write, checked on load, and loading works under NativeAOT (ADR-0014, ADR-0006).

- [ ] A JSON Theme names its base Theme and its Token values per Theme Variant, and loads into the same data as a Theme built in code.
- [ ] A JSON schema is generated from the Token registry, and a Token added to the registry appears in it.
- [ ] Unknown Tokens, values of the wrong type and text and background Token pairs below WCAG minimum contrast (`Contrast.Wcag`) are reported with messages that name the Token.
- [ ] An invalid Theme falls back to its base Theme and never breaks the app.
- [ ] Loading uses source-generated or hand-written parsing, with no reflection, and passes the NativeAOT smoke app without warnings.
- [ ] The styling guide shows a JSON Theme and its validation messages.
