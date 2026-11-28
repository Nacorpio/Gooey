# 03: The display policy and the Error Summary

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** errors appear at the right moment, and a submit attempt leads the user straight to every problem.

- [ ] When errors show is a public display policy Strategy. The default shows a Field's error after it first loses focus or on a submit attempt, and live after that.
- [ ] On a submit attempt, focus moves to the first invalid Field.
- [ ] An optional Error Summary at the top lists every error, each linking to its Field.
- [ ] Message strings are localizable.
- [ ] Tests cover the default policy, a replaced policy through a fake, focus on submit and the summary's links.
