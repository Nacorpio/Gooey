# 03: Presence

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** an Avatar shows whether the person is available, in a way every user can tell apart, with statuses and looks that apps and Themes customize.

- [ ] Online, away, busy, do not disturb and offline are built in, each with its own color Token and its own shape.
- [ ] Apps, Extensions and Themes register their own statuses in an open registry, each with a name, a color Token, a shape (an icon glyph or a Path), Automation text and whether it counts as available.
- [ ] Registering a status without a shape, or with the same color and shape as another, is reported; status names are public contract (ADR-0023).
- [ ] Themes restyle any status through Tokens and the Presence Part's Styles, and an app can replace the Presence Visual.
- [ ] Presence is a Part at the Avatar's bottom-end corner by default, placed correctly for circles and rounded squares and mirrored in right-to-left layouts; its corner, size and ring are Tokens.
- [ ] The status is bound to a Signal, and a change redraws only that Avatar.
- [ ] The status text joins the Avatar's Automation name.
- [ ] Golden images cover every built-in status and a registered one in light, dark and high contrast, and tests cover registration, the reported conflicts, a Signal change and the Automation name.
