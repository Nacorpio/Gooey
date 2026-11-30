# UnitsNet Extension

A future Extension package, `Gooey.UnitsNet`, with Components for entering and showing physical quantities through the UnitsNet library. It is designed from scratch for Gooey; nothing is taken from Silo's `Silo.Controls.UnitsNet`.

## Goals

- Users can enter, read and convert quantities (length, mass, temperature and so on) in the unit they prefer.
- The core of Gooey never references UnitsNet; apps that do not need units do not pay for it.
- The package is built only on public Gooey APIs (ADR-0004). Anything it cannot do through them is a gap in the core API, to be fixed there.

## Components

| Component | What it does |
| --- | --- |
| Quantity Input | A number field with a unit picker. Parses text such as `5 cm` or `2.5 in` using UnitsNet's unit abbreviations, and converts the value when the unit changes. |
| Quantity Display | Shows a quantity in the user's preferred unit system and precision. |
| Quantity Slider | A slider whose range and ticks are quantities, for example 0 to 100 °C. |
| Unit Picker | Lists the units of one quantity type, grouped by metric and imperial. |

## Integration with Gooey

- **Animation**: quantities are animatable (ADR-0009), interpolated in the quantity's base unit, so animating from 1 m to 50 cm passes through sensible values.
- **Commands and Agents**: Commands can take quantity parameters, described to an LLM as `{ "value": 5, "unit": "Centimeter" }` (ADR-0010).
- **UI Documents**: the Components can be used in LLM-built UI (ADR-0013), with quantity properties in the generated schema.
- **Accessibility**: the Automation Tree reads a value with its full unit name ("5 centimeters"), not its abbreviation.

## Prerequisites

The package cannot start until these are done. Each is an issue under `issues/`.

1. `01-unitsnet-nativeaot-probe.md`: confirm UnitsNet works under NativeAOT.
2. `02-generic-value-input-behaviors.md`: value input Behaviors that are generic over the value type.
3. `03-extensible-animatable-types.md`: Extensions can make types they do not own animatable.
4. `04-extensible-schema-types.md`: Extensions can contribute JSON schemas for their types.
5. `05-unit-system-preference.md`: a user preference for metric or imperial units.

Note (2026-11-30): the package registers through `AddExtension` with the Extension Id `unitsnet` (`docs/specs/extensions/spec.md`), so it also waits for extensions Stage 1.

Note (2026-11-28): the Scrub Field of `docs/specs/creative-and-pro-tool-controls/spec.md` takes its units from this extension.

## Out of scope

- Custom units and quantity types that UnitsNet does not define.
- Unit conversion logic of our own; UnitsNet does the conversion.
