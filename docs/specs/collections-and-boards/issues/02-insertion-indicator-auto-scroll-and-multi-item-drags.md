# 02: Insertion indicator, auto-scroll and dragging several items

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** users see where a drag will land, can drag past the visible part of a list, and can carry several items at once.

- [ ] An insertion indicator shows where the items will land; a target that refuses the payload shows that it refuses it.
- [ ] Near a scrollable edge the target auto-scrolls, faster the closer the pointer is; the speed and edge size are Tokens.
- [ ] Dragging several selected items shows a stack preview with a count badge, and drops them in their selection order.
- [ ] A drop between two collections removes the items from the source and inserts them into the target.
- [ ] A drop in another window of the app receives the payload as data, never as Elements (ADR-0024).
