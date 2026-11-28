# 08: Grant storage

Status: ready-for-agent
Type: task
Blocked by: 07

**What to build:** the permissions a user grants to installed gadgets are stored per user and per gadget identity, cannot be added by another program editing a file, and follow the gadget through updates.

- [ ] Grants are keyed by gadget ID and publisher (the signature when the package is signed) and stored in the host's local app data folder.
- [ ] The grants file carries an HMAC whose key is protected with DPAPI, and a file that fails the check is treated as having no grants.
- [ ] When a new gadget version declares more sources, only the added ones are reported as needing consent; removed ones are revoked automatically.
- [ ] Grants record when each source was last used.
- [ ] First-party compiled gadgets that bind to their own app's Signals need no grants.
- [ ] Tests cover storing, tampering, an update with added and removed sources, and first-party gadgets.
