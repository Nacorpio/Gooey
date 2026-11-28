# 02: Validators

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** apps validate Fields with built-in and custom rules, including asynchronous checks against a server and rules that compare Fields.

- [ ] A Validator is a public Strategy attached to a Field, running synchronously or asynchronously as a `ValueTask`.
- [ ] Asynchronous Validators are cancelled when the value changes again and run after a debounce set by a Token.
- [ ] Built-in rules: required, length, range, pattern and custom.
- [ ] Cross-field rules attach to the Form and mark every Field they involve.
- [ ] Tests use fake Validators that are slow, failing and cancellable, with the Animation Clock driving the debounce exactly.
