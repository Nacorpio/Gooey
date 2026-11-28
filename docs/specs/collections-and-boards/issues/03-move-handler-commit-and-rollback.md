# 03: Move Handler commit and rollback

Status: ready-for-agent
Type: task
Blocked by: 01, alerts-and-feedback Stage 1 (Info Bar), components Wave 3 (Toast)

**What to build:** apps confirm or refuse each move, and a refused move slides back with a reason.

- [ ] A move is shown at once; the app's Move Handler then receives the source collection, the items, the target collection and the index.
- [ ] The Move Handler can answer synchronously or asynchronously.
- [ ] Accepted: the app updates its Signal Collection and the move settles without a second jump.
- [ ] Refused or failed: the items animate back to where they were, and the reason appears in an Info Bar or a Toast.
- [ ] Moves between two collections go through the target's Move Handler.
- [ ] Without a Move Handler the behavior from ticket 01 stays unchanged.
- [ ] Tests use a fake Move Handler that accepts, refuses, delays or throws, and step the Animation Clock by hand.
