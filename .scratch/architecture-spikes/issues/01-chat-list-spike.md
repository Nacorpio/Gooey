# Measure the Chat List spike for ADR-0002 and ADR-0003

Status: needs-triage
Type: prototype

ADR-0002 (own GPU renderer) and ADR-0003 (data-oriented Element storage) are the two largest bets in Gooey's design, and they stay `proposed` until a measurement supports them. This spike measures both on the Scenario that matters most: a long Chat List.

## Task

Build the same Scenario twice, in throwaway projects outside the main code:

- **(A) Gooey's design**: Element data as structs in arrays addressed by ID (ADR-0003), drawn by a minimal Direct3D 12 renderer with instanced quads and a glyph atlas (ADR-0002, ADR-0016).
- **(B) Baseline**: one heap object per Element, drawn with SkiaSharp.

Both show a Chat List of 100,000 messages of varying height (one to ten lines of text), virtualized, in a window on the development machine. Scroll it programmatically at a fixed speed for at least 30 seconds and measure, per frame:

- frame time (p50, p95, p99);
- bytes allocated (`GC.GetAllocatedBytesForCurrentThread`) and garbage collection counts;
- startup time to the first frame.

Text shaping may use HarfBuzzSharp in both variants (ADR-0020), so that only storage and rendering differ.

## Done when

- The results for both variants are recorded under `## Answer` in this file, with the hardware, the SDK version, and the code changes that were needed to get each variant to its best result.
- The answer applies the decision rule from ADR-0002 and ADR-0003: accept both if (A) has a clearly better p99 frame time and allocates 0 bytes per frame; if (A) only wins on allocations, accept ADR-0003 and reconsider ADR-0002.
- The status of ADR-0002 and ADR-0003 is updated to match.
