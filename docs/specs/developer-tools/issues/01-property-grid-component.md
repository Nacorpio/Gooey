# Build the Property Grid Component

Status: needs-triage
Type: task
Blocked by: core-framework M5, and components Wave 3 (Select and the Overlay Components; Wave 2 for Text Box and Number Box)

A public Component that lists the properties of an object or an Element, grouped by category, with an editor per property type (text, number, Boolean, enum, color, Token reference, Style Variant). Editors are looked up in a registry, so Extensions can add editors for their own types, for example the UnitsNet quantities of `docs/specs/unitsnet-extension/`.

## Done when

- The Property Grid edits the properties, Styles per Part, Style Variant and Tokens of a selected Element, and the change appears at the next frame.
- Property metadata comes from source generators, not reflection (NativeAOT, ADR-0001).
- It has a Scenario benchmark with 500 properties (ADR-0012).
