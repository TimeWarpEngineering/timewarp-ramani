# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch vs master: runtime profile types and rules (`source/timewarp-ramani-classes/profiles/`, `uml/`,
builders, `definition-validator.cs`), generator reader and validator (`profile-interpreter.cs`,
`class-model-interpreter*.cs`, `generator-profile-validator.cs`, `class-model-model.cs`, diagnostics), Pele class
writer and the beta.5 rename adapters, docs, glossary, tests and examples, `Directory.Packages.props`.

## Summary

The change adds UML 2.5.1 profiles in the 1A shape: `Profile` classes owning nested stereotype records,
`[Extends]`, `[StereotypeConstraint]`, `ApplyProfile<T>()`, `.Apply(new X(...))` on class, enumeration, association and
generalization, the runtime rules CM013/CM014/CM016/CM017, the generator reader over `IObjectCreationOperation` with
an equatable model and CM013–CM016, and the Pele notation through Pele 1.0.0-beta.5. Runtime and generator rules
mirror each other closely, the docs and glossary cover the DSL, and the Results record the build and the four
affected test runners. The Pele adapters' beta.5 changes are mechanical renames. Pele decodes entities and SVG-escapes
`TaggedValues` itself, so raw tag strings are safe (checked in the decompiled `ClassRenderer.TaggedLinesOf`).
One real defect: the generator rejects explicit arguments to nullable value-type tags, which the docs say are
supported.

## Issues

### Issue 1 — Severity: bug
- File: source/timewarp-ramani-classes-generators/interpreter/profile-interpreter.cs:211
- Description: `ReadTag` takes `argumentOperation.Value.ConstantValue` for an explicit argument. For a tag typed as a
  nullable value type (`int? Size = null`, `Persistence? Mode = null`), the argument is wrapped in an implicit
  nullable `IConversionOperation`, and that conversion has no constant value. So `new X(Size: 2)` or
  `new X(Mode: Persistence.View)` reports CM015 "must be a compile-time constant", an error that breaks the user's
  build. `documentation/class-model-profiles.md` says tag values may be "numbers, `bool`, `char`, `string`, enums,
  and their nullable forms", and `CanHoldConstant` deliberately unwraps `Nullable<T>`, so this is a supported input
  that fails. No test covers it: the example and generator test profiles only use `string?` (a reference type, which
  converts without a nullable wrapper).
  Targeted check (one command, to confirm this suspected bug): a file-based app at `/tmp/r042check/check.cs` that binds
  `new R(2, P.B, 5)` for `record R(int? Size = null, P? Mode = null, long L = 0)` with Microsoft.CodeAnalysis.CSharp
  5.12.0 and prints each argument's `Value.ConstantValue.HasValue`. Output:
  `Size: int? HasValue=False kind=Conversion`, `Mode: P? HasValue=False kind=Conversion`,
  `L: long HasValue=True kind=Conversion`.
- Suggestion: when the argument value is an `IConversionOperation` to `Nullable<T>` with no constant, read the
  operand's `ConstantValue` (after the operand's own conversion to `T`). Keep enum mapping on the unwrapped value.
  Add a generator test with an `int?` and an enum-`?` tag given explicitly (value read, not CM015), and the runtime
  counterpart (`TaggedValue.Value`, `IsDefault`).
- Status: open

### Issue 2 — Severity: suggestion
- File: source/timewarp-ramani-classes/profiles/profile-rules.cs:730 (and
  source/timewarp-ramani-classes-generators/validators/generator-profile-validator.cs:78)
- Description: `Metaclass.Operation` is declarable, but neither `ProfileRules.Elements` nor the generator's `Elements`
  lists operations. A profile with `[Extends(Metaclass.Operation, IsRequired = true)]` is therefore silently not
  enforced: a model whose classes have operations passes CM014. The sibling case, a required `Property` extension,
  is handled the other way (every attribute is flagged, as the generator Design comment says). Two metaclasses that
  cannot carry stereotypes yet behave in opposite ways, and the Operation case violates `isRequired` without a word.
- Suggestion: treat operations like attributes in both `Elements` lists (each operation of a class is an element of
  `Operation` with no stereotypes), so a required Operation extension reports CM014 consistently; or report a clear
  diagnostic for a required extension on a metaclass no builder can stereotype yet. Add one conformance test.
- Status: open

### Issue 3 — Severity: nit
- File: source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs:97
- Description: `ClassModelBuilder.ApplyProfile<T>()` throws on a second application of the same profile, but the
  generator adds the duplicate silently (and then reports each CM014 twice, once per copy). A chain the generator
  accepts throws at `Definition()` time; the other duplicate rules are caught at compile time.
- Suggestion: report CM010 (or a profile diagnostic) on a repeated `ApplyProfile<T>()` with the same type name, and
  skip the duplicate.
- Status: open

### Issue 4 — Severity: nit
- File: tests/timewarp-ramani-classes-tests/generator/class-model-generator.profiles.cs:249
- Description: The generator's CM016 has two branches (profile not applied; record not nested in a `Profile`). Only
  the first has a generator test. The runtime has both (`conformance/profiles.cs`).
- Suggestion: add a generator test for a stereotype record declared outside any profile.
- Status: open
