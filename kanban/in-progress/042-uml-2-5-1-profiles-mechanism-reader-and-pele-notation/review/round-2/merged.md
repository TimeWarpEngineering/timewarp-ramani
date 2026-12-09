# Round 2 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

Final counts across rounds 1 and 2 (stable IDs carried from round 1; no new findings in round 2).

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-classes-generators/interpreter/profile-interpreter.cs:213
- Description: explicit `int?` / `Enum?` tag argument reported CM015.
- Source: general (round 1)
- Disposition notes: re-verified in round 2. `Constant` unwraps the `Nullable<T>` conversion and coerces the operand
  to the underlying type; generator and run-time tests cover `int?`, `long?` and `Persistence?`.

### M2 — Severity: suggestion — Status: fixed
- File: source/timewarp-ramani-classes/uml/model-operation.cs:43; source/timewarp-ramani-classes/profiles/profile-rules.cs:137; source/timewarp-ramani-classes-generators/validators/generator-profile-validator.cs:91
- Description: a required Operation extension was never checked.
- Source: general (round 1)
- Disposition notes: re-verified in round 2. Operations are `Metaclass.Operation` elements in both rule sets; CM014
  tests at run time and in the generator; docs updated.

### M3 — Severity: nit — Status: fixed
- File: source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs:101
- Description: the generator accepted a repeated `ApplyProfile<T>()`.
- Source: general (round 1)
- Disposition notes: re-verified in round 2. CM010 and the duplicate is skipped; test added.

### M4 — Severity: nit — Status: fixed
- File: tests/timewarp-ramani-classes-tests/generator/class-model-generator.profiles.cs:334
- Description: no generator test for CM016's "not nested in a profile" branch.
- Source: general (round 1)
- Disposition notes: re-verified in round 2. Test `StereotypeOutsideAProfile_Should_ReportCm016`.

## Duplicates / conflicts

- None. Single reviewer. Two observations in `general.md` (constraint-signature message omits `ModelOperation`; a
  line break in a Design comment) were not raised as findings.

## Goal and task alignment

- Round 1 found no misread; the fix delta stays inside the task and the restatement. No new misread.
- Recorded gates: fix-pass `./bin/dev build` passed; `timewarp-ramani-classes-tests` 164 passed, 0 failed. The record
  covers the delta. No gate was re-run in review.

## Evidence

- No screenshots were listed under evidence/ for this review.
