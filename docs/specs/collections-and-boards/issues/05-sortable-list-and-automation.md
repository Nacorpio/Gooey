# 05: Sortable List and Automation

Status: ready-for-agent
Type: task
Blocked by: 02, 03, 04

**What to build:** a Sortable List that apps drop in, and moves that Agents can make.

- [ ] Sortable List is a List Box preset with drag handles and Reorderable on, virtualized as List Box is.
- [ ] Collections expose the List and Selection patterns through Automation (ADR-0008).
- [ ] The `collection.move` Command has a generated schema (ADR-0010) and goes through the same Move Handler as a drag.
- [ ] Its Command Risk is safe by default; an app can raise it for one collection.
