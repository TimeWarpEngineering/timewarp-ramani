# Round 3 — merged findings
**Date:** 2026-11-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 1 | 4 | 0 |

## Resolved from earlier rounds

M1 to M11 were fixed in round 2 and are not touched by `6979b8d..4841741`.

| ID | Severity | Status | Disposition notes |
|----|----------|--------|-------------------|
| M12 | nit | fixed | `_` is written as `__` and other non-alphanumerics as `_` plus four hex digits. The `A.B` and `A_B` pair emits both records (probe Q1 and driver test `DotAndUnderscoreTypeKeys_Should_EmitBoth`). The case-only residual is tracked as M13. |

## Issues

### M13 — Severity: nit — Status: open
- File: source/timewarp-ramani-classes-generators/interpreter/class-model-interpreter.cs:428
- Description: Roslyn compares hint names with `OrdinalIgnoreCase`. The type keys `A.Foo` and `A.foo` with model `x` produce `A_002EFoo_002Ex.g.cs` and `A_002Efoo_002Ex.g.cs`. `AddSource` (`class-model-generator.cs:46`) throws CS8785, and the generator emits nothing for any chain (probe Q2). The Design-region claim that distinct keys stay distinct holds only under ordinal comparison.
- Suggestion: Escape uppercase letters, append a stable hash of the raw key, or deduplicate case-insensitively in the output step. Add a driver test with the Q2 pair and correct the Design-region sentence.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- Single reviewer. M13 is the case-insensitive part of M12, so it gets a new id and M12 stays fixed.
