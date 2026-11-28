# 11: Theme through Parts and Tokens

Status: ready-for-agent
Type: task
Blocked by: 05, and core-framework M5 (Styles per Part, Tokens, Themes), not yet ticketed

**What to build:** a Theme restyles Markdown without CSS: every block kind is a Part that Styles and Tokens target (ADR-0014, ADR-0019).

- [ ] Heading 1 to 6, Paragraph, Code Block, Inline Code, Quote, Table, List Item and Link are Parts.
- [ ] Default styles come from Tokens, and the built-in Themes style Markdown in light, dark and high contrast.
- [ ] Spacing follows Density.
- [ ] Changing the Theme restyles rendered Markdown without re-parsing it.
- [ ] Golden images cover Markdown in each built-in Theme Variant.
