# 09: Policy file

Status: ready-for-agent
Type: task
Blocked by: 08

**What to build:** an administrator or an app provides a policy that allows or denies data sources and publishers, and the host applies it before asking the user anything.

- [ ] A policy file, or a registry policy, lists allowed and denied data sources and publishers.
- [ ] Denied sources are never offered for consent; allowed sources are granted without asking.
- [ ] A policy can allow the Personal plus Outbound combination, which is forbidden by default.
- [ ] Invalid policy entries are reported by name and ignored.
- [ ] Tests cover allowing, denying, the combination rule, and an invalid policy.
