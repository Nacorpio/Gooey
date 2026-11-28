# 06: Expandable Text

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** long text clamped to a few lines with "Show more" and "Show less".

- [ ] Expandable Text clamps to N lines, a Token with a default of 3; the toggle appears only when the text is clamped.
- [ ] Expanding and collapsing animate the height on the Animation Clock; Reduced Motion turns the animation off.
- [ ] The expanded state is a bindable Signal, stored by item key in virtualized lists.
- [ ] Automation exposes the ExpandCollapse pattern.
- [ ] Tests step the Animation Clock by hand and recycle rows in a virtualized list to check that the state follows the item.
