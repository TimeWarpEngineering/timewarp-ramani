# Round 2 — merged findings
**Date:** 2026-11-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Resolved prior

### M1 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-classes/operation-rules.cs:64
- Description: Round 1: CM008 did not treat an operation named `{Name}Core` as a member, on the class or a general. Round 2 re-checked the fix. Both validators now do. The definition path checks each ancestor's operations. The generator path checks every feature in the lineage.
- Suggestion: Closed on this delta. No further change.
- Source: general
- Disposition notes: Verified on `3ea69dc..5d1ad9f`. Classes suite: 123 passed, 0 failed, including `Operations_Given_.CoreNameTakenByASiblingOperation_Should_FailCm008`, `CoreNameTakenByAGeneralOperation_Should_FailCm008`, and `ClassModelGeneratorOperations_Given_.OperationNamedLikeACoreMethod_Should_ReportCm008`.

### M2 — Severity: bug — Status: fixed
- File: source/timewarp-ramani-classes-generators/emitters/operation-emitter.cs:84
- Description: Round 1: the guard treated only the literal `1` as a single required return, and CM012 treated only `1` and `0..1` as single. Round 2 re-checked the fix. The post-state follows `TypeOf`, so `1..1` (and `01`) uses the returned record and `0..1` stays on `this`. `IsSingle` is the parsed upper bound 1.
- Suggestion: Closed on this delta. No further change.
- Source: general
- Disposition notes: Verified on `3ea69dc..5d1ad9f`. `GuardedOperation_Should_NameTheFailingCondition` checks `Step` (`Returns("Counter", "1..1")`) returns 2, and the emitted guard passes `ramaniResult`. `UndeclaredMemberThroughAOneToOneRole_Should_ReportCm012` reports `w.Maker.Label` past a `1..1` role.

## Issues

None.

## Duplicates / conflicts

- No new findings. M1 and M2 keep their ids, status fixed.
