# Confirm that UnitsNet works under NativeAOT

Status: ready-for-agent
Type: research

The UnitsNet Extension depends on UnitsNet parsing, converting and formatting quantities in a NativeAOT app. UnitsNet's unit lookup and parsing may use reflection or resource lookups that trimming removes, so this must be confirmed before any other work on the package.

## Task

Create a throwaway console app outside the Gooey repo, targeting net11.0 with `PublishAot` enabled and the latest UnitsNet package. In it:

- parse `"5 cm"`, `"2.5 in"` and `"20 °C"` with UnitsNet's parser, in at least two cultures;
- convert each to another unit;
- format each with its abbreviation and with its full unit name;
- list all units of `Length` the way a Unit Picker would.

Publish it with NativeAOT and run the published executable.

## Done when

- The results are recorded under `## Answer` in this file: every trim or AOT warning from the publish, verbatim, and whether each operation gave the correct result in the published executable.
- The answer ends with a recommendation: use UnitsNet as is, use it with specific workarounds, or write a parsing layer of our own.
