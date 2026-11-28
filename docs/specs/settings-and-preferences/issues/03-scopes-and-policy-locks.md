# 03: Scopes and machine policy locks

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** settings resolve across default, user and workspace scopes, and an administrator can lock any setting.

- [ ] Scopes from lowest to highest: default, user, optional workspace; the effective value is the highest scope that sets it.
- [ ] Machine policy is read from the registry for Group Policy through a public policy source Strategy.
- [ ] A locked setting cannot be written by anyone; the lock and its reason are exposed for the UI and Automation.
- [ ] Tests use a fake policy source and cover every scope combination.
