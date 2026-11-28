# 06: Password Box

Status: ready-for-agent
Type: task
Blocked by: components Wave 2 (Text Box)

**What to build:** a password input that helps users type it right and shows the app's password policy.

- [ ] A reveal toggle shows and hides the text.
- [ ] A caps-lock warning reads the platform keyboard-state service when the box gains focus and as keys change.
- [ ] An optional strength meter whose rules are a public Strategy.
- [ ] Paste is allowed; copy and cut are never allowed, also while revealed.
- [ ] Tests use a fake keyboard-state service and a fake strength Strategy, and check that copy is refused.
