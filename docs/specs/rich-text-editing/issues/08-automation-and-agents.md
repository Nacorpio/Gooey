# 08: Automation and Agents

Status: ready-for-agent
Type: task
Blocked by: 03, 04

**What to build:** screen readers announce formatting, and Agents read and edit the document as structure.

- [ ] The Rich Text Box exposes the UIA Text pattern with bold, italic, heading level and link attributes.
- [ ] Agents read the document as Markdown or as a JSON node tree that follows the Schema.
- [ ] `richtext.applySteps` applies structured edits; an Agent's Steps form one Undo Stack entry labeled with the Agent's name.
- [ ] Tests in the headless window assert on Text pattern attributes, both reads and Agent undo.
