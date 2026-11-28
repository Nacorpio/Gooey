# 02: Steps and the scale Commands

Status: ready-for-agent
Type: task
Blocked by: 01, and core-framework 06 (Command registry)

**What to build:** a user or Agent steps the UI Scale up and down through a fixed list, and resets it to 100 %, with three ready-made Commands (ADR-0010).

- [ ] The steps are a Token, by default 50, 67, 75, 80, 90, 100, 110, 125, 150, 175, 200, 250 and 300 %, and apps and Themes can replace the list.
- [ ] `view.scale.increase` and `view.scale.decrease` move to the next step up or down, also from a scale set between steps through the API, and stop at the ends of the list.
- [ ] `view.scale.reset` sets 100 %.
- [ ] Each Command has a safe Command Risk and reports whether it can run (for example, increase cannot at 300 %).
- [ ] Tests invoke each Command in a headless window, including at both ends and from a value between steps.
