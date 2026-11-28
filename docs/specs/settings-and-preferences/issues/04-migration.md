# 04: Migration

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** stored settings survive upgrades and downgrades.

- [ ] Each settings record has a version.
- [ ] `[SettingRenamedFrom("old.key")]` moves a stored value to a renamed key.
- [ ] A type change goes through a migration method that the generator calls in version order.
- [ ] Unknown stored keys are kept, so a downgrade loses nothing.
- [ ] A stored value that is no longer valid falls back to the default, and the fallback is logged.
- [ ] Tests load stored files from older versions covering each case.
