# 06: Automation, golden images and the App Shell Scenario

Status: ready-for-agent
Type: task
Blocked by: 03, 05, and core-framework M7 (Automation), not yet ticketed

**What to build:** Stage 1 is closed by complete Automation, a visual matrix and a Scenario of a busy app frame.

- [ ] Roles: `navigation` for the Navigation View, `tree` for nested items, `status` for the Status Bar (ADR-0008); route changes are announced.
- [ ] Golden images (WARP) of each region and Navigation View mode, each Density, right-to-left, light, dark and high contrast.
- [ ] A Scenario (ADR-0012): an App Shell with 1,000 Navigation View items whose Badges update 100 times a second, plus live Status Bar items, at a p99 frame time under 8 ms and 0 bytes allocated per frame.
