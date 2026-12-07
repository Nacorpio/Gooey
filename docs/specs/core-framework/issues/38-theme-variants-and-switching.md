# 38: Theme Variants and switching

Status: ready-for-agent
Type: task
Blocked by: 37

**What to build:** one Theme defines light, dark and high-contrast Theme Variants, and switching the Variant restyles the window once, not per frame.

- [ ] A Theme defines Token values per Theme Variant; a Variant it leaves out takes the base Theme's Variant, and a Token a Variant leaves out takes the Theme's default value.
- [ ] The active Variant is a Signal in the Environment, so only the Elements that read a Token that changed are redrawn when it is written.
- [ ] Switching Variant rebuilds the resolved tables once and causes one layout pass, with no per-frame work.
- [ ] The platform's light, dark or high-contrast setting can be passed in as the default; reading the real operating-system setting belongs to `desktop-integration` 03.
- [ ] A headless test switches Variant and checks the drawn colors and the invalidation causes.
- [ ] The styling guide explains Theme Variants.
