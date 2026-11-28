# 07: CI check for missing and stale reviews

Status: ready-for-agent
Type: task
Blocked by: 06, core-framework 01 (CI)

**What to build:** CI reports every built-in Component with no approved review for its current version (feature 22).

- [ ] `dotnet gooey review --check` lists each built-in Component whose current version hash has no approved record, full or quick, and says whether the record is missing or stale.
- [ ] CI runs the check as a warning.
- [ ] A setting turns the warning into an error; the spec's rule is to turn it on once every built-in Component has an approved review.
- [ ] Tests cover an approved, a stale and a missing Component.
