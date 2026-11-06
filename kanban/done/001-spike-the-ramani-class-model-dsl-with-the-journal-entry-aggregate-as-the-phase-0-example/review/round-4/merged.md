# Round 4 — merged findings
**Date:** 2026-11-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 5 | 0 |

## Resolved from earlier rounds

M1 to M12 were fixed in earlier rounds. The delta `4841741..e3a6e23` does not touch them.

| ID | Severity | Status | Disposition notes |
|----|----------|--------|-------------------|
| M13 | nit | fixed | Uppercase letters are now written as `_` plus four hex digits, so the only uppercase characters left in a hint are escape hex digits. Hints for distinct keys stay distinct under `OrdinalIgnoreCase`. The driver test `CaseOnlyTypeKeys_Should_EmitBoth` emits both `A.Foo` and `A.foo` (model `x`) with no CS8785. The Design region was corrected. 31 tests pass. |

## Issues

No new findings.

## Duplicates / conflicts

- Single reviewer. None.
