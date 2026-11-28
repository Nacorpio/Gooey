# 05: Mixed refresh-rate monitors Scenario

Status: ready-for-agent
Type: task
Blocked by: 04, and core-framework 11 (headless windows in CI)

**What to build:** frame pacing stays correct when monitors run at different refresh rates. The Chat List spike found that a 144 Hz plus 60 Hz setup disturbs frame pacing; this ticket reproduces that, makes pacing follow the monitor that holds the window, and keeps it measured.

- [ ] Pacing follows the refresh rate of the monitor that holds the window, and switches when the window moves.
- [ ] A Scenario measures missed frames on a 144 Hz plus 60 Hz setup, and its result on the reference machine is recorded in this file.
- [ ] Where CI cannot reproduce two monitors, the Scenario is marked to run on the reference machine, and the reason is stated in this file.
- [ ] Moving a window between the monitors misses no more frames than the Scenario's budget allows.
