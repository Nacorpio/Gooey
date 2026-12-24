# 08: Budget middleware

Status: resolved
Type: task
Blocked by: 02

**What to build:** an app sets a cost or token limit per session, per Agent or per day, and requests past the limit stop with a clear error instead of running up a bill.

- [x] A Budget decorator wraps any chat or decision provider and implements the same interface.
- [x] Limits can be set in cost or tokens, scoped per session, per Agent or per day.
- [x] Usage is counted from each response's reported usage; a request that would start past the limit fails with the quota-exceeded error kind.
- [x] The remaining budget is readable, so the UI can show it.
- [x] Tests cover each scope, the limit being reached mid-session, and a new day resetting a daily limit.
