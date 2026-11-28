# 06: Relative Time with shared boundary wake-ups

Status: ready-for-agent
Type: task
Blocked by: 05, and core-framework M2 (Animation Clock), not yet ticketed

**What to build:** an app shows timestamps such as "5 min ago" that update by themselves without ticking.

- [ ] Relative Time shows a `DateTimeOffset` as relative text through the formatter from 05, relative to the `TimeProvider` in the Environment.
- [ ] It schedules one Animation Clock wake-up at the next unit boundary (minute, hour, day); all visible Relative Time Elements share one wake-up per boundary, and only Elements whose text changes redraw.
- [ ] A Tooltip shows the absolute time; the Automation name is the full absolute date and time.
- [ ] Relative Time is usable as a Data Grid cell template and by the Chat List for timestamps.
- [ ] Tests use a fake `TimeProvider` and step the Animation Clock to assert wake-up counts and redraws.
