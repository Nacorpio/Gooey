# Confirm that UnitsNet works under NativeAOT

Status: resolved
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

## Answer

Probed on 2026-11-28 with UnitsNet 5.75.1 (the latest stable release on NuGet), .NET SDK 11.0.100-rc.1.26425.128 (a release candidate, not GA), `win-x64`, `PublishAot=true`. The probe was a throwaway console app outside the repo.

**Result: everything works under NativeAOT.** All 26 checks passed in the published executable, and its output was identical, line for line, to the same app on the normal runtime.

| Area | Checks | Result |
| --- | --- | --- |
| Typed parsing | `Length.Parse` and `Temperature.Parse` of `5 cm`, `2.5 in`, `20 °C` in en-US, and `2,5 in`, `20 °C` in de-DE | pass |
| Conversion | 5 cm to in (1.97 in), 2.5 in to mm (63.5 mm), 20 °C to °F (68 °F) | pass |
| Formatting | abbreviation (`cm`), abbreviation in de-DE (`in`), unit names (`Centimeter` / `Centimeters`) | pass |
| Unit Picker data | `Length.Info.UnitInfos` lists 42 units; `UnitParser.Parse<LengthUnit>("cm")` | pass |
| Type-erased API, which a generic Quantity Input needs | `Quantity.Parse(provider, Type, string)`, `Quantity.TryParse`, `Quantity.From(value, Enum)`, `ToUnit(Enum)`, `Quantity.Infos` (135 quantity types), `Quantity.ByName` | pass |
| Methods named in the warnings below | `GetAllUnitAbbreviationsForQuantity`, `UnitParser.Parse(string, Type)`, `UnitParser.TryParse(string, Type)`, `UnitConverter.Convert`, `ConvertByName`, `ConvertByAbbreviation`, `UnitConverter.Default.TryGetConversionFunction` | pass |

`UnitConverter.Default.TryGetConversionFunction` for centimeters to inches returned no function on both runtimes, so that is UnitsNet's behavior, not an AOT effect.

### Publish warnings, verbatim

With the default settings, UnitsNet's warnings are collapsed:

```
UnitsNet.dll : warning IL2104: Assembly 'UnitsNet' produced trim warnings. For more information see https://aka.ms/il2104
UnitsNet.dll : warning IL3053: Assembly 'UnitsNet' produced AOT analysis warnings.
```

With `-p:TrimmerSingleWarn=false` there are four:

```
ILC : AOT analysis warning IL3050: UnitsNet.UnitAbbreviationsCache.GetAllUnitAbbreviationsForQuantity(Type,IFormatProvider): Using member 'System.Enum.GetValues(Type)' which has 'RequiresDynamicCodeAttribute' can break functionality when AOT compiling. It might not be possible to create an array of the enum type at runtime. Use the GetValues<TEnum> overload or the GetValuesAsUnderlyingType method instead.
ILC : AOT analysis warning IL3050: UnitsNet.UnitParser.Parse(String,Type,IFormatProvider): Using member 'System.Enum.GetValues(Type)' which has 'RequiresDynamicCodeAttribute' can break functionality when AOT compiling. It might not be possible to create an array of the enum type at runtime. Use the GetValues<TEnum> overload or the GetValuesAsUnderlyingType method instead.
ILC : AOT analysis warning IL3050: UnitsNet.UnitParser.TryParse(String,Type,IFormatProvider,Enum&): Using member 'System.Enum.GetValues(Type)' which has 'RequiresDynamicCodeAttribute' can break functionality when AOT compiling. It might not be possible to create an array of the enum type at runtime. Use the GetValues<TEnum> overload or the GetValuesAsUnderlyingType method instead.
ILC : Trim analysis warning IL2075: UnitsNet.UnitConverter.RegisterDefaultConversions(UnitConverter): 'this' argument does not satisfy 'DynamicallyAccessedMemberTypes.NonPublicMethods' in call to 'System.Type.GetMethod(String,BindingFlags)'. The return value of method 'System.Collections.Generic.IEnumerator`1<Type>.Current.get' does not have matching annotations. The source value must declare at least the same requirements as those declared on the target location it is assigned to.
```

The publish also reported `NU1903` for `Microsoft.DotNet.ILCompiler` 11.0.0-rc.1.26425.128 (GHSA-p3jp-9v83-76w9). That is the RC1 compiler package, not UnitsNet.

### What the warnings mean

- The three IL3050 warnings come from `Enum.GetValues(Type)` in the overloads that take the unit enum as a `Type`. They worked in this probe because the enum types were kept, but nothing guarantees that for every enum in every app.
- The IL2075 warning comes from `UnitConverter` finding conversion methods by reflection. All conversions tried worked, but a trimmer could remove a method that is only found this way.
- The warnings are a risk, not a failure: they mark code that the compiler cannot prove safe.

### Recommendation

**Use UnitsNet as is, with specific workarounds.** Do not write our own parsing layer.

1. In `Gooey.UnitsNet`, call only the generic and typed APIs, such as `UnitParser.Parse<TUnit>`, `Length.Parse` and `GetDefaultAbbreviation(Enum, provider)`. Never call the overloads that take a unit enum as `Type`, nor `UnitConverter.ConvertByName` or `ConvertByAbbreviation`.
2. Convert with `ToUnit` on the quantity, not through `UnitConverter`.
3. Keep a NativeAOT smoke test of the package in CI (this probe is a good start), so a UnitsNet upgrade that breaks AOT is caught.
4. Document that apps using `Gooey.UnitsNet` see the IL2104 and IL3053 warnings from UnitsNet at publish time, and that they are known and covered by the smoke test.
5. Run this probe again on the .NET 11 GA SDK, and check UnitsNet's next major version for AOT annotations before the package ships.

One display detail for the Quantity Components: UnitsNet 5 computes in `double`, so `UnitConverter.ConvertByName(20, "Temperature", "DegreeCelsius", "DegreeFahrenheit")` gives `67.99999999999999`. Its default `ToString` rounds this to `68 °F`; Gooey's formatting must round too and never show raw `double` text.