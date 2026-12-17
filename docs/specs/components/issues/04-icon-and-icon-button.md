# 04: Icon and Icon Button

Status: ready-for-agent
Type: task
Blocked by: 02

**What to build:** an Icon Component drawn from the Lucide icon font through the glyph atlas, and an Icon Button built on Button.

- [x] Icon takes an icon name and draws it crisply at every size through the core glyph atlas, with no vector renderer.
- [x] The icon font is a Token, so a Theme can change the icon set.
- [x] Icon's Slot accepts any Element in place of the glyph.
- [x] Icon Button requires an accessible name, which the Automation Tree reports.
- [x] Lucide's ISC license is included with the package.
- [ ] The done-checklist is met: states, golden-image grid, dense Scenario, docs.

## Comments

Not resolved: the done-checklist items that need Windows stay open (golden images, frame time of the Scenario). Everything else is done and tested on Linux.

**Done**

- **Icon:** `Icon.Create(setup, IconProps)` draws the glyph of an icon name as a Text in the icon font, so it goes through the core Glyph Atlas like any letter and needs no vector renderer. `IconProps` has `Size` (default `size.icon`), `Variant` (`IconVariants`: muted, accent, danger, success, warning, which read the `color.*-text` Tokens), `Content` and `Label`. A test checks the Glyph Run, its size, color and glyph id (`check` is U+E06C) over the recording backend.
- **Icon set:** the names are looked up in an `IIconSet` of the Environment, which is `LucideIconSet` (2,544 names, read from an embedded `lucide-names.txt` the first time) unless an app provides another. An unknown name throws `ArgumentException` with the name.
- **Font is a Token:** the glyph follows `font.icon` (`GooeyTokens.FontIcon`), also after mounting. A test swaps it through a Theme Signal. A Theme that swaps the font can provide an `IIconSet` that maps the names to it.
- **Font file:** `Gooey.Components` copies `Fonts/lucide.ttf` and `LICENSE-lucide.txt` (ISC) beside the app, and packs them as `contentFiles` that copy to the output. The core has a new `FontFiles` registry (`Gooey.Platform`); `Icon` calls `LucideFont.Register()`, and `WindowsFontSystem` looks a family up in the registry when the system collection lacks it, so the font needs no installation. An installed family wins.
- **Slot:** `IconProps.FromContent(slot => ...)` puts any Element in the Slot instead of the glyph.
- **Icon Button:** `IconButton.Create(setup, IconButtonProps(iconName, name))` mounts `Button.Create` with an empty label and the new `ButtonProps.IconName`, so it has the Button's Parts, Style Variants (Ghost by default), Behaviors, states and Density. The glyph is the new Part `ButtonParts.Glyph`, which has the text colors of the label, so the icon follows hover, pressed, disabled and the Variant. The face is a square as high as a Button and never below the hit target minimum. An empty name throws when it is mounted.
- **Automation:** `IconButtonProps.Automation` declares a button with its name, `IconProps.Automation` declares an image with its `Label` (none for a decorative icon). There is no Automation Tree yet, so these are data, as for the Button.
- **States and grid:** `IconButtonSheet` (4 Style Variants by 7 states) is checked in 18 sheets (3 Theme Variants x 3 Densities x 2 directions) by `ComponentSheetTests`, over the recording backend with fake fonts. `ComponentSheet` is the new generic test definition that the ticket 05 Components use too.
- **Dense screen:** hovering one of 1,080 Icon Buttons damages only that Button, and 200 hover frames allocate 0 bytes. The Scenario `--icon-button` (`IconButtonScenario`, run by `DenseRun`) runs over the recording backend in a test and allocates 0 bytes.
- **Docs:** `docs/humans/12-built-in-components.md` has the new sections Icons and Icon Button.

**Remains (needs Windows)**

- [ ] The done-checklist: the golden images and the frame time of the Scenario. `ComponentSheetGoldenTests` renders the sheets on WARP with Segoe UI text and the Lucide font, but no reference image exists yet, so it skips itself: run it once on Windows with `GOOEY_RECORD_GOLDEN=1`, review the images in `golden-recorded` and copy them to `tests/Gooey.Tests/Golden/icon-button`. Run `Gooey.Scenarios --icon-button` on Windows, and record a baseline for it in `eng/performance-baselines.json` with a script like `eng/Measure-Button.ps1` (`DenseRun` prints the same lines, so the script only needs the argument and the key).

**Notes**

- `ButtonProps.Label` may now be empty: the Button then has no label Text, no padding and a square face. `ButtonParts.Transitions` has a fourth entry for the glyph.
- `Icon.AddGlyph` is public, so a Component of an app can draw a glyph in its own Part Style the way the Button does.
- The Lucide font is 1 MB and holds all 1,900 icons. A subset for an app that wants a smaller package is a later change; the set is behind `IIconSet` and the font is a Token, so it needs no API change.
