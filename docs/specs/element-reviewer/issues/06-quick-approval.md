# 06: Quick approval

Status: ready-for-agent
Type: task
Blocked by: 05

**What to build:** a Component can be approved from the terminal before the wizard exists, so Wave 1 can be reviewed now.

- [ ] `dotnet gooey review <Component> --approve --comment "<text>"` records an approval for the current version hash.
- [ ] The record marks the approval as quick and names the reviewer from their git identity, with the time and the comment.
- [ ] A quick approval updates `pull-request.md` with the approval, so the screenshot block in the pull request shows who approved and how.
- [ ] A quick approval for an older hash does not count for the current one.
- [ ] A later full wizard review (Stage 2) replaces a quick approval for the same hash.
- [ ] Tests run the CLI in-process with an in-memory store.
