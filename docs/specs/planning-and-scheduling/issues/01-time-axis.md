# 01: Time Axis

Status: ready-for-agent
Type: task
Blocked by: viewers-and-canvas 01 (Pan and Zoom), date-and-time 04 (culture and calendar systems)

**What to build:** one horizontal time scale that every timeline in Gooey can share.

- [ ] The Time Axis in `Gooey.Components` maps `DateTimeOffset` to x and back.
- [ ] Ticks for each zoom level from minutes to years, with culture-aware labels.
- [ ] Optional collapsed non-working time, such as nights and weekends.
- [ ] Horizontal pan and zoom on Pan and Zoom; lanes are virtualized.
- [ ] Tests cover round trips, ticks at every zoom in several cultures, and collapsed time.
