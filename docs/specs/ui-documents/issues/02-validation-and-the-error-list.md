# 02: Validation and the error list

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** a partly wrong document still shows its valid parts, and the caller gets errors a model can repair from.

- [ ] An invalid node (unknown `type`, missing required property, wrong value type, Component outside the Vocabulary) renders as an error placeholder; its valid siblings and ancestors render normally.
- [ ] The caller gets a structured error list, each error with a JSON path and a reason worded for a model to act on.
- [ ] Malformed JSON renders the parts parsed before the fault and reports the fault's position.
- [ ] Error placeholders are styled by Tokens and expose their reason in the Automation data.
- [ ] Tests feed malformed, unknown and mistyped documents and assert on the placeholders and the error list.
