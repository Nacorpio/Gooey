# 05: Context Menu providers

Status: ready-for-agent
Type: task
Blocked by: 04

**What to build:** a Context Menu collects items from the Element, its ancestors and Extensions, so common items are added once.

- [ ] A public provider Strategy contributes items; providers run for the Element, then its ancestors along the input route, then Extensions.
- [ ] Items are grouped into sections with separators and ordered by group and priority.
- [ ] Text Elements contribute Cut, Copy, Paste and Select All, enabled by the selection and the clipboard.
- [ ] An empty result opens no menu.
- [ ] Tests use fake providers to check the chain order, sections, priorities and Extension contributions.
