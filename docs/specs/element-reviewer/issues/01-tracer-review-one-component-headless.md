# 01: Tracer: review one Component headless

Status: ready-for-agent
Type: task
Blocked by: core-framework 11 (headless windows in CI), components 02 (Button)

**What to build:** the thinnest path from `dotnet gooey review Button` to a Review Record on disk, before any reviewer window exists.

- [ ] `Gooey.Reviewer` depends on `Gooey`, `Gooey.Components` and `Gooey.Testing`; `Gooey.Tool` is a .NET tool with a `review` command.
- [ ] `dotnet gooey review Button` renders every combination of Button's interaction states × Style Variants × Theme Variants in the `Gooey.Testing` headless window on WARP.
- [ ] The screenshots match Button's golden images pixel for pixel.
- [ ] The command writes `record.json`, a `summary.md` contact sheet that shows every cell with its labels, and one PNG per cell.
- [ ] The command also writes `pull-request.md` and `pull-request.png`: the screenshot of Button in its default state and Theme Variant, with its version hash, for the pull request that carries the review (story 38). `summary.md` links to both.
- [ ] Until ticket 02 lands, Button's states and Style Variants may be listed by hand in the tracer.
- [ ] The CLI runs in-process through its public entry point in tests, against a temporary folder.
