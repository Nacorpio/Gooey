# 02: Agent Badge for one Agent

Status: ready-for-agent
Type: task
Blocked by: 01, core-framework M8 (Overlays), components 02 (Button) and 10 (Progress)

**What to build:** the Agent Badge as the default presenter, showing one Agent's mission, progress and steps.

- [ ] Starting a session shows the collapsed badge with the Agent's name, its mission in one line and its progress ("step 3 of 7").
- [ ] Expanding it, by pointer or keyboard, shows the full mission and every step with its state, updating as the Agent proceeds.
- [ ] The badge is an Overlay above popups, at the corner set by a Token (top end by default, top left in right-to-left layouts), below the Title Bar in every Chrome Mode and visible in fullscreen.
- [ ] The cost shows when the session reports it, formatted for the locale.
- [ ] When the session ends, a summary shows for 5 seconds, longer while hovered or focused, then the badge hides.
- [ ] It meets the components done-checklist: Parts, Style Variants, states, keyboard, declared Automation semantics, golden images, reduced motion.
- [ ] A Scenario with a 50-step session updating while a Chat List scrolls allocates 0 bytes per frame.
- [ ] `docs/humans/08-automation-and-agents.md` describes the presenter guarantee.
