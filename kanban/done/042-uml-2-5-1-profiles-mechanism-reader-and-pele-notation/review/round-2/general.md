# Round 2 — general
**Date:** 2026-12-09
**Scope reviewed:** fix-pass delta since round 1: commit `2a4fbf2` (9 files, +253 / −15) and the kitchen record in
`b6540bf` (`## Results` fix-pass gates, `### How to validate`).

## Summary

The fix pass closes all four round-1 findings. `ProfileInterpreter.Constant` reads the operand of a conversion to
`Nullable<T>` and coerces it to the underlying type (the enum's underlying type for an enum tag); `ReadTag` already
unwraps `Nullable<T>` into `tagTypeSymbol`, so `int?`, `long?` and `Persistence?` reach the right branch, and the
enum-member mapping still runs afterwards. `ModelOperation` implements `IStereotypedElement` with
`Metaclass.Operation` and no stereotypes, and both rule sets (`ProfileRules.Elements` and
`GeneratorProfileValidator`) list operations, so a required Operation extension reports CM014 at run time and in the
generator. A repeated `ApplyProfile<T>()` reports CM010 and is skipped. Each fix has a test, and the docs say so.
Risk is low.

## Re-verification of round-1 findings

- **M1 (bug) — fixed.** `profile-interpreter.cs` `Constant` / `Coerce`. Tests `NullableTags_Should_ReadTheGivenValues`
  (generator: `Size=2`, `Mode=View enum`, `Rows=3 default` as `3L`, `Count=null default`; run time: the same values).
  `Coerce` only catches `InvalidCastException`, `OverflowException` and `FormatException` and returns null, which
  falls back to CM015; no silent wrong value.
- **M2 (suggestion) — fixed.** `model-operation.cs`, `profile-rules.cs:137`, `generator-profile-validator.cs:91`.
  Tests `RequiredOperationExtension_Should_ReportCm014` (generator) and `RequiredOperationExtension_Should_FailCm014`
  (run time).
- **M3 (nit) — fixed.** `class-model-interpreter.cs:101`. Test `RepeatedApplyProfile_Should_ReportCm010`; reuses the
  CM010 "chain cannot be read" descriptor, consistent with the other generator-side builder-throw cases.
- **M4 (nit) — fixed.** Test `StereotypeOutsideAProfile_Should_ReportCm016`.

## Issues

None raised on the delta.

Observations, not findings:

- `stereotype-reader.cs:155`'s constraint-signature message lists the allowed element types without
  `ModelOperation`. The check itself (`IsAssignableTo(IStereotypedElement)`) now accepts a `ModelOperation`
  parameter, but no builder applies a stereotype to an operation, so such a constraint can never run. Leaving it out
  of the message is defensible until operations take `.Apply`.
- `i-stereotyped-element.cs` Design comment has an early line break (`it. Has and`). Cosmetic.

## Recorded gates

Fix-pass `## Results` record `./bin/dev build` passed and the `timewarp-ramani-classes-tests` runner at 164 passed,
0 failed, which covers every edited file in the delta. No gate was re-run in review.
