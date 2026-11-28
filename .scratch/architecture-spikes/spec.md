# Architecture spikes

Measurements and checks that must happen before Gooey's foundations are built on. Each one settles a decision that is too expensive to change later.

## Issues

1. `01-chat-list-spike.md`: measure ADR-0002 (own GPU renderer) and ADR-0003 (data-oriented Element storage) against a baseline, and accept or reconsider them.
2. `02-harfbuzz-nativeaot-probe.md`: confirm that HarfBuzzSharp works under NativeAOT (ADR-0020).
3. `03-reserve-nuget-prefix.md`: reserve the `Gooey.` package ID prefix on NuGet (ADR-0021). This needs the owner's NuGet account, so it is for a human.
4. `04-paced-frame-renderer-measurement.md`: measure the renderer with paced frames and equal text quality, to accept or revise ADR-0002 (issue 01 accepted ADR-0003 and left ADR-0002 to reconsider).
