# 04: Review Record schema and version hash

Status: ready-for-agent
Type: task
Blocked by: 01

**What to build:** a Review Record with a published schema, keyed by a version hash that changes only when something a user or caller can see changes.

- [ ] `record.json` follows a JSON Schema published with `Gooey.Reviewer`, covering every section listed in the spec; sections later stages fill are present and empty.
- [ ] Records are validated against the schema when written and read.
- [ ] The version hash covers the Component's golden images and its public API surface.
- [ ] Tests: changing a golden image or a public member makes the hash change; changing only a method body or a private member does not.
- [ ] The record holds identity (Component, hash, commit, Gooey version, previous record) and environment (operating system, DPI, GPU, Theme, Theme Variant, Density, locale, text direction, reduced motion, high contrast).
