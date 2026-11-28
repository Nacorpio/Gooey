# 03: Size, DPI, Density, stress content and right-to-left

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** the dimensions beyond the main matrix, each varied one at a time against the defaults (features 2 and 3).

- [ ] Size (small and huge containers), DPI scale (100, 150, 200 and 300 percent), every registered Density, and right-to-left each get their own row in the contact sheet, with every other dimension at its default.
- [ ] Every `string` property gets the built-in stress samples: empty, one character, long unbroken words, 10,000 characters, mixed scripts (Arabic, CJK) and emoji with zero-width joiners.
- [ ] Authors add their own samples with an attribute on the property.
- [ ] `dotnet gooey review <Component> --cell <dimensions>` renders any other combination on demand.
- [ ] Tests check the cells produced for a Component with one Style Variant and one `string` property, and an author sample.
