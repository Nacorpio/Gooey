# 02: Status Indicator

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** a status shown as a dot, icon, label or pill, always with a name.

- [ ] Dot, Icon, Label and Pill Style Variants; Dot is 8 px at the default Density.
- [ ] Every variant has the Kind's Automation text as its accessible name.
- [ ] The Kind is bound to a Signal; a change redraws only that indicator.
- [ ] A `running` Kind spins on the Animation Clock; Reduced Motion stops it.
- [ ] Tests step the Animation Clock by hand and assert on Automation names.
