# 06: The Message Template and the default template

Status: ready-for-agent
Type: task
Blocked by: 05, components Wave 1, markdown 05 (Markdown View), and identity-and-reactions 01 (Avatar)

**What to build:** each kind of message gets its own Visual through a Message Template, and Gooey ships a dense, polished default template.

- [ ] A Message Template Strategy maps a message kind to a Visual; Elements of the same kind are recycled and keep no state from their previous message.
- [ ] The default template shows avatar, name and time on the first message of a group, a Markdown body, an attachment Slot, a reply preview, a reactions row and a delivery or edited state.
- [ ] Every part of the default template is a Token or a Slot, and it follows Density and the built-in Gooey Theme.
- [ ] An attachment that loads and changes height keeps the anchored message in place.
- [ ] Golden images cover the default template at each Density, in light and dark, and right-to-left.
