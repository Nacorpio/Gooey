# 02: Review metadata generator

Status: ready-for-agent
Type: task
Blocked by: 01, core-framework track B (source generator)

**What to build:** the state matrix comes from each Component's generated metadata, never from hand-written lists (feature 1).

- [ ] `Gooey.Generators` emits review metadata per Component: interaction states from its Behavior, its Style Variants and its Parts.
- [ ] The reviewer builds the matrix from that metadata; the hand-written list from ticket 01 is removed.
- [ ] Works under NativeAOT, with no reflection.
- [ ] Generator tests compare the metadata for Button, Checkbox and Radio Group with snapshot files.
