# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-classes-generators/interpreter/profile-interpreter.cs:211
- Description: An explicit argument to a nullable value-type tag (`int?`, `Enum?`) is an implicit nullable
  conversion with no constant value, so the generator reports CM015 "must be a compile-time constant" and breaks the
  build. The docs say nullable forms are supported. Confirmed with one targeted Roslyn check (see general.md Issue 1):
  `int?` and `P?` arguments have `ConstantValue.HasValue == false`; `long` has a value.
- Suggestion: unwrap the nullable conversion and read the operand's constant; add generator and runtime tests with an
  explicit `int?` and enum-`?` tag.
- Source: general
- Disposition notes: fixed — `ProfileInterpreter.Constant` unwraps the nullable conversion and converts the operand constant to the underlying type; generator test `NullableTags_Should_ReadTheGivenValues` and run-time test of the same name.

### M2 — Severity: suggestion — Status: fixed
- File: source/timewarp-ramani-classes/profiles/profile-rules.cs:730; source/timewarp-ramani-classes-generators/validators/generator-profile-validator.cs:78
- Description: A required `Operation` extension is never checked (operations are not elements in either rule set),
  while a required `Property` extension flags every attribute. `isRequired` on Operation passes silently.
- Suggestion: list operations as `Operation` elements in both rule sets (or reject the unenforceable case with a clear
  diagnostic); add a conformance test.
- Source: general
- Disposition notes: fixed — `ModelOperation` implements `IStereotypedElement`; both `Elements` lists include operations; tests `RequiredOperationExtension_Should_ReportCm014` (generator) and `RequiredOperationExtension_Should_FailCm014` (run time); docs updated.

### M3 — Severity: nit — Status: fixed
- File: source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs:97
- Description: The generator accepts a repeated `ApplyProfile<T>()` (and doubles each CM014), while `Build()` throws.
- Suggestion: report the duplicate at compile time and skip it.
- Source: general
- Disposition notes: fixed — CM010 on a repeated `ApplyProfile<T>()`, duplicate skipped; test `RepeatedApplyProfile_Should_ReportCm010`.

### M4 — Severity: nit — Status: fixed
- File: tests/timewarp-ramani-classes-tests/generator/class-model-generator.profiles.cs:249
- Description: No generator test for CM016's "record not nested in a Profile" branch.
- Suggestion: add one.
- Source: general
- Disposition notes: fixed — generator test `StereotypeOutsideAProfile_Should_ReportCm016`.

## Duplicates / conflicts

- None. Single reviewer.

## Goal and task alignment

- The restatement matches the task. No misread. The restatement says `.Apply` reaches "the last association and the
  last generalization"; the implementation uses a configure-lambda overload on Association, Aggregation, Composition
  and Generalization instead, and Results say so. The task names no mechanism, and task 043's association-end lambdas
  can extend `AssociationBuilder`, so this is a recorded design choice, not a misread.
- Package bumps: TimeWarp.Pele beta.4 → beta.5 and the three ASP.NET Components packages 11.0.0 → 11.0.1, with the
  rest listed as already latest and Shouldly kept at stable 4.3.0 with a reason. The beta.5 adapter changes in the
  class, sequence, state and use-case writers are mechanical renames.
- Recorded gates: `./bin/dev build` passed; the four affected test runners passed (158 / 36 / 45 / 35). The record
  covers the change. No gate was re-run in review.

## Evidence

- No screenshots were listed under evidence/ for this review.
