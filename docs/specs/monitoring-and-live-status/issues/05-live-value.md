# 05: Live Value

Status: ready-for-agent
Type: task
Blocked by: 02, date-and-time 06 (Relative Time)

**What to build:** a value that shows its age and dims when its source stops sending.

- [ ] A Live Value shows a value and its timestamp, with its age through Relative Time on a shared clock.
- [ ] Past a stale threshold Token, it dims and shows the `stale` Status; past a second threshold, `unknown`.
- [ ] Automation exposes the value, its timestamp and whether it is stale.
- [ ] Tests use a fake time source and step through both thresholds.
